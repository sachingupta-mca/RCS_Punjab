using System;
using System.IO;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RcsPunjabCoperateSociety.Configurations;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Exceptions;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;
using RcsPunjabCoperateSociety.Models.Workflow;
using RcsPunjabCoperateSociety.Models.Society;

namespace RcsPunjabCoperateSociety.Services;

public class ApplicationRegistrationService : IApplicationRegistrationService
{
    private readonly IApplicationRegistrationRepository _repository;
    private readonly IApplicableActRepository _applicableActRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<ApplicationRegistrationService> _logger;
    private readonly IWorkflowCasesRepository _workflowCasesRepository;
    private readonly string _documentsRoot;
    private readonly ICertificateGenerationService _certificateGenerationService;
    private const string RegistrationDocumentsFolder = "registrations";

    public ApplicationRegistrationService(
        IApplicationRegistrationRepository repository,
        IApplicableActRepository applicableActRepository,
        IMapper mapper,
        IOptions<FileStorageOptions> fileStorageOptions,
        ILogger<ApplicationRegistrationService> logger,
        IWorkflowCasesRepository workflowCasesRepository,
        ICertificateGenerationService certificateGenerationService)
    {
        _repository = repository;
        _applicableActRepository = applicableActRepository;
        _mapper = mapper;
        _logger = logger;
        _workflowCasesRepository = workflowCasesRepository;
        _certificateGenerationService = certificateGenerationService;
        _documentsRoot = ResolveDocumentsRoot(fileStorageOptions?.Value);
    }

    public async Task<ApplicationRegistrationSummaryDto> SaveSocietyContactDetailsAsync(SocietyContactDetailsRequestDto request, CancellationToken cancellationToken)
    {
        var contactDetails = _mapper.Map<SocietyContactDetails>(request);
        var application = await _repository.UpsertSocietyContactDetailsAsync(contactDetails, request.ApplicantUserId, request.CreatedByUserId, cancellationToken);
        _logger.LogInformation("Society contact details saved for application {ApplicationId}", application.ApplicationId);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    } 


    public async Task<ApplicationRegistrationSummaryDto> UpdateSocietyContactDetailsAsync(SocietyContactDetailsRequestDto request, CancellationToken cancellationToken)
    {
        if (!request.ApplicationId.HasValue || request.ApplicationId.Value == Guid.Empty)
        {
            throw new BadRequestException("ApplicationId is required when updating society contact details.");
        }

        var existingApplication = await _repository.GetAsync(request.ApplicationId.Value, cancellationToken);
        if (existingApplication is null)
        {
            throw new NotFoundException($"Application {request.ApplicationId.Value} was not found.");
        }

        if (!IsApplicantEditable(existingApplication))
        {
            throw new ConflictException($"Application {request.ApplicationId.Value} is not in draft status and cannot be edited.");
        }

        var contactDetails = _mapper.Map<SocietyContactDetails>(request);
        contactDetails.ApplicationId = request.ApplicationId.Value;
        var application = await _repository.UpsertSocietyContactDetailsAsync(contactDetails, request.ApplicantUserId, request.CreatedByUserId, cancellationToken);
        _logger.LogInformation("Society contact details updated for application {ApplicationId}", application.ApplicationId);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<ApplicationRegistrationSummaryDto> SaveMembersAsync(MembersUpsertRequestDto request, CancellationToken cancellationToken)
    {
        var memberModels = request.Members.Select(memberDto =>
        {
            var model = _mapper.Map<MemberDetail>(memberDto);
            model.MemberId = memberDto.MemberId ?? Guid.Empty;
            model.ApplicationId = request.ApplicationId;
            model.CreatedBy = request.UpdatedByUserId;
            model.CreatedOn = DateTime.UtcNow;
            return model;
        }).ToList();

        var application = await _repository.UpsertMembersAsync(request.ApplicationId, request.UpdatedByUserId, memberModels, request.MemberCsvFileUrl, cancellationToken);
        _logger.LogInformation("Members upserted for application {ApplicationId}", application.ApplicationId);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<ApplicationRegistrationSummaryDto> SaveDocumentsAndFeesAsync(DocumentsAndFeeRequestDto request, CancellationToken cancellationToken)
    {
        var documentModels = request.Documents.Select(docDto =>
        {
            var model = _mapper.Map<DocumentUploadDetail>(docDto);
            model.DocumentId = docDto.DocumentId ?? Guid.Empty;
            model.ApplicationId = request.ApplicationId;
            model.UploadedBy = request.UpdatedByUserId;
            model.UploadedOn = DateTime.UtcNow;
            return model;
        }).ToList();

        var application = await _repository.GetAsync(request.ApplicationId, cancellationToken);
        if (application is null)
        {
            throw new InvalidOperationException($"Application {request.ApplicationId} was not found.");
        }

        if (application.SocietyContactDetails is null)
        {
            throw new InvalidOperationException($"Society contact details are required before submitting documents for application {request.ApplicationId}.");
        }

        var applicableAct = await _applicableActRepository.GetByIdAsync(application.SocietyContactDetails.ApplicableActId, cancellationToken);
        if (applicableAct is null)
        {
            throw new InvalidOperationException($"Applicable act {application.SocietyContactDetails.ApplicableActId} was not found.");
        }

        var feeDetail = _mapper.Map<FeeDetail>(request.FeeDetail);
        feeDetail.ApplicationId = request.ApplicationId;
        feeDetail.CalculatedBy = request.UpdatedByUserId;
        feeDetail.CalculatedOn = DateTime.UtcNow;
        feeDetail.EstimatedRegistrationFee = applicableAct.RegistrationFee;
        feeDetail.CalculatedRegistrationFee = applicableAct.RegistrationFee;

        var updatedApplication = await _repository.UpsertDocumentsAndFeesAsync(request.ApplicationId, request.UpdatedByUserId, documentModels, feeDetail, cancellationToken);
        _logger.LogInformation("Documents and fees saved for application {ApplicationId} with applicable act {ActId}", request.ApplicationId, applicableAct.ActId);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(updatedApplication);
    }

    public async Task<IReadOnlyCollection<DocumentRequirementStatusDto>> GetDocumentRequirementsAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await _repository.GetAsync(applicationId, cancellationToken);
        if (application is null)
        {
            throw new InvalidOperationException($"Application {applicationId} was not found.");
        }

        var requirements = await _repository.GetDocumentRequirementsAsync(applicationId, cancellationToken);
        return requirements.Select(_mapper.Map<DocumentRequirementStatusDto>).ToList();
    }

    public async Task<DocumentUploadDto> UploadDocumentAsync(Guid applicationId, Guid uploadedByUserId, int documentTypeId, IFormFile file, Guid? documentId, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new ArgumentException("A file must be provided for upload.", nameof(file));
        }

        var application = await _repository.GetAsync(applicationId, cancellationToken);
        if (application is null)
        {
            throw new InvalidOperationException($"Application {applicationId} was not found.");
        }

        DocumentUploadDetail? existingDocument = null;
        if (documentId.HasValue)
        {
            existingDocument = await _repository.GetDocumentAsync(applicationId, documentId.Value, cancellationToken);
            if (existingDocument is null)
            {
                throw new InvalidOperationException($"Document {documentId.Value} was not found for application {applicationId}.");
            }
        }

        var sanitizedName = SanitizeFileName(file.FileName);
        var resolvedDocumentId = documentId ?? Guid.NewGuid();
        var extension = Path.GetExtension(sanitizedName);
        var savedFileName = $"{documentTypeId}_{resolvedDocumentId}{extension}";
        var relativePath = BuildRelativeStoragePath(applicationId, savedFileName);
        var absolutePath = GetAbsolutePath(relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
        await using (var destination = new FileStream(absolutePath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(destination, cancellationToken);
        }

        try
        {
            var documentModel = new DocumentUploadDetail
            {
                DocumentId = resolvedDocumentId,
                ApplicationId = applicationId,
                DocumentTypeId = documentTypeId,
                OriginalFileName = sanitizedName,
                StoragePath = NormalizeRelativePath(relativePath),
                FileSizeBytes = file.Length,
                UploadedOn = DateTime.UtcNow,
                UploadedBy = uploadedByUserId
            };

            var savedDocument = await _repository.UpsertDocumentAsync(documentModel, cancellationToken);
            if (existingDocument is not null && !string.Equals(existingDocument.StoragePath, savedDocument.StoragePath, StringComparison.OrdinalIgnoreCase))
            {
                TryDeletePhysicalFile(existingDocument.StoragePath);
            }

            _logger.LogInformation("Document {DocumentId} uploaded for application {ApplicationId}", savedDocument.DocumentId, applicationId);
            return _mapper.Map<DocumentUploadDto>(savedDocument);
        }
        catch
        {
            TryDeletePhysicalFile(relativePath);
            throw;
        }
    }

    public async Task<string> UploadMemberDocumentAsync(Guid applicationId, Guid memberId, string documentType, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            throw new ArgumentException("A file must be provided for upload.", nameof(file));

        if (string.IsNullOrWhiteSpace(documentType))
            throw new ArgumentException("Document type is required.", nameof(documentType));

        var application = await _repository.GetAsync(applicationId, cancellationToken);
        if (application is null)
            throw new InvalidOperationException($"Application {applicationId} was not found.");

        var sanitizedName = SanitizeFileName(file.FileName);
        var extension = Path.GetExtension(sanitizedName);
        var savedFileName = $"member_{memberId}_{documentType}{extension}";
        var relativePath = BuildRelativeStoragePath(applicationId, savedFileName);
        var absolutePath = GetAbsolutePath(relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
        await using (var destination = new FileStream(absolutePath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(destination, cancellationToken);
        }

        return NormalizeRelativePath(relativePath);
    }

    public async Task<(string FileName, byte[] Content, string ContentType)?> GetDocumentAsync(Guid applicationId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await _repository.GetDocumentAsync(applicationId, documentId, cancellationToken);
        if (document is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(document.StoragePath))
        {
            return null;
        }

        var absolutePath = ResolveExistingDocumentPath(document.StoragePath);
        if (string.IsNullOrWhiteSpace(absolutePath))
        {
            return null;
        }

        var content = await File.ReadAllBytesAsync(absolutePath, cancellationToken);
        var contentTypeProvider = new FileExtensionContentTypeProvider();
        if (!contentTypeProvider.TryGetContentType(document.OriginalFileName, out var contentType))
        {
            contentType = "application/octet-stream";
        }

        return (document.OriginalFileName, content, contentType);
    }

    private string? ResolveExistingDocumentPath(string storagePath)
    {
        if (string.IsNullOrWhiteSpace(storagePath))
        {
            return null;
        }

        if (Path.IsPathRooted(storagePath))
        {
            return File.Exists(storagePath) ? storagePath : null;
        }

        var normalized = NormalizeRelativePath(storagePath);
        var primary = GetAbsolutePath(normalized);
        if (File.Exists(primary))
        {
            return primary;
        }

        var baseDir = AppContext.BaseDirectory;
        var fallback = Path.GetFullPath(Path.Combine(baseDir, normalized));
        if (File.Exists(fallback))
        {
            return fallback;
        }

        var workingDir = Directory.GetCurrentDirectory();
        var fallbackWorking = Path.GetFullPath(Path.Combine(workingDir, normalized));
        if (File.Exists(fallbackWorking))
        {
            return fallbackWorking;
        }

        return null;
    }

    public async Task<bool> DeleteDocumentAsync(Guid applicationId, Guid documentId, CancellationToken cancellationToken)
    {
        var application = await _repository.GetAsync(applicationId, cancellationToken);
        if (application is null)
        {
            throw new InvalidOperationException($"Application {applicationId} was not found.");
        }

        var existingDocument = await _repository.GetDocumentAsync(applicationId, documentId, cancellationToken);
        if (existingDocument is null)
        {
            return false;
        }

        var deleted = await _repository.DeleteDocumentAsync(applicationId, documentId, cancellationToken);
        if (deleted)
        {
            TryDeletePhysicalFile(existingDocument.StoragePath);
            _logger.LogInformation("Document {DocumentId} deleted for application {ApplicationId}", documentId, applicationId);
        }

        return deleted;
    }

    public async Task<ApplicationRegistrationSummaryDto> SubmitApplicationAsync(ApplicationSubmissionRequestDto request, CancellationToken cancellationToken)
    {
        var existingApp = await _repository.GetAsync(request.ApplicationId, cancellationToken);
        if (existingApp == null)
        {
            throw new InvalidOperationException($"Application {request.ApplicationId} was not found.");
        }
        var oldStatusCode = existingApp.CurrentStatusCode;

        var application = await _repository.SubmitApplicationAsync(request.ApplicationId, request.SubmittedByUserId, request.Remarks, cancellationToken);
        
        await _workflowCasesRepository.RecordWorkflowHistoryAsync(
            request.ApplicationId,
            oldStatusCode,
            application.CurrentStatusCode,
            request.SubmittedByUserId,
            request.Remarks,
            "REGISTRATION");

        _logger.LogInformation("Application {ApplicationId} submitted by {UserId}", application.ApplicationId, request.SubmittedByUserId);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<ApplicationRegistrationSummaryDto?> GetByIdAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await _repository.GetAsync(applicationId, cancellationToken);
        return application is null ? null : _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<IReadOnlyCollection<ApplicationRegistrationSummaryDto>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken)
    {
        var applications = await _repository.GetByApplicantAsync(applicantUserId, cancellationToken);
        return applications.Select(_mapper.Map<ApplicationRegistrationSummaryDto>).ToList();
    }

    public async Task<PagedResult<ApplicationRegistrationSummaryDto>> GetByApplicantPagedAsync(
        Guid applicantUserId,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var (items, total) = await _repository.GetByApplicantPagedAsync(
            applicantUserId,
            search,
            pageNumber,
            pageSize,
            cancellationToken);

        return new PagedResult<ApplicationRegistrationSummaryDto>
        {
            Items = items.Select(_mapper.Map<ApplicationRegistrationSummaryDto>).ToList(),
            TotalCount = total,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<IssueCertificateResponseDto> IssueCertificateAsync(
        Guid applicationId,
        IssueCertificateRequestDto request,
        Guid issuedByUserId,
        CancellationToken cancellationToken)
    {
        // Validate application exists
        var application = await _repository.GetAsync(applicationId, cancellationToken);
        if (application is null)
        {
            throw new NotFoundException($"Application {applicationId} was not found.");
        }

        // Validate application is in approved status
        if (!string.Equals(
            application.CurrentStatusCode,
            WorkflowStatusCodes.ApprovedPendingSigning,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException(
                $"Certificate can only be issued for applications in '{WorkflowStatusCodes.ApprovedPendingSigning}' status. " +
                $"Current status is '{application.CurrentStatusCode}'.");
        }

        // Validate society contact details exist
        if (application.SocietyContactDetails is null)
        {
            throw new ConflictException(
                $"Society contact details are required before issuing certificate for application {applicationId}.");
        }

        _logger.LogInformation(
            "Issuing certificate for application {ApplicationId} with certificate number {CertificateNumber}",
            applicationId,
            request.CertificateNumber);

        // Generate Certificate PDF
        // Create a temporary SocietyMaster object for generation (since the real one isn't created yet)
        var tempSociety = new SocietyMaster
        {
            RegistrationNumber = request.CertificateNumber,
            SocietyName = application.SocietyContactDetails.ProposedSocietyName,
            RegisteredAddress = application.SocietyContactDetails.ProposedRegisteredAddress,
            // DistrictName = application.SocietyContactDetails.DistrictName, // Removed as property doesn't exist on SocietyMaster
            RegistrationDate = request.RegistrationDate,
            // Additional details if needed
        };

        var pdfBytes = _certificateGenerationService.GenerateCertificate(application, tempSociety);
        
        // Save PDF to storage
        var fileName = $"Certificate_{request.CertificateNumber}_{application.ApplicationNumber}.pdf"; 
        // Sanitize filename
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(invalidChar, '_');
        }

        var relativePath = BuildRelativeStoragePath(applicationId, fileName);
        var absolutePath = GetAbsolutePath(relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
        await File.WriteAllBytesAsync(absolutePath, pdfBytes, cancellationToken);

        // Update request with generated path
        request.CertificatePath = NormalizeRelativePath(relativePath);
        request.CertificateIssuedOn = DateTime.UtcNow;

        // Create society master record and map user
        var societyId = await _repository.CreateSocietyFromApplicationAsync(
            applicationId,
            request.RegistrationDate,
            request.CertificateNumber,
            request.CertificatePath,
            request.CertificateIssuedOn,
            issuedByUserId,
            cancellationToken);

        _logger.LogInformation(
            "Successfully created society {SocietyId} from application {ApplicationId}",
            societyId,
            applicationId);

        // Return response
        return new IssueCertificateResponseDto
        {
            SocietyId = societyId,
            ApplicationId = applicationId,
            SocietyName = application.SocietyContactDetails.ProposedSocietyName,
            RegistrationNumber = application.ApplicationNumber,
            RegistrationDate = request.RegistrationDate,
            CertificateNumber = request.CertificateNumber,
            CertificatePath = request.CertificatePath,
            CertificateIssuedOn = request.CertificateIssuedOn ?? DateTime.UtcNow,
            Message = $"Certificate issued successfully. Society '{application.SocietyContactDetails.ProposedSocietyName}' has been registered with ID {societyId}. The applicant has been mapped to the society and their role updated to 'societyuser'."
        };
    }

    public async Task<(string FileName, byte[] Content, string ContentType)?> GetCertificateAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await _repository.GetAsync(applicationId, cancellationToken);
        if (application is null)
        {
            return null;
        }

        if (application.SocietyDetails is null || string.IsNullOrWhiteSpace(application.SocietyDetails.CertificatePath))
        {
            return null;
        }

        var storagePath = application.SocietyDetails.CertificatePath;
        var absolutePath = ResolveExistingDocumentPath(storagePath);
        
        if (string.IsNullOrWhiteSpace(absolutePath))
        {
            _logger.LogWarning("Certificate file not found for application {ApplicationId} at path {StoragePath}", applicationId, storagePath);
            return null;
        }

        try 
        {
            var content = await File.ReadAllBytesAsync(absolutePath, cancellationToken);
            var fileName = Path.GetFileName(storagePath);
            var contentType = "application/pdf"; // Certificates are typically PDFs
            
            // Try to detect content type if possible, otherwise default to PDF
            new FileExtensionContentTypeProvider().TryGetContentType(fileName, out var detectedType);
            if (!string.IsNullOrWhiteSpace(detectedType))
            {
                contentType = detectedType;
            }

            return (fileName, content, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading certificate file for application {ApplicationId}", applicationId);
            throw;
        }
    }



    public async Task<bool> DeleteDraftAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await _repository.GetAsync(applicationId, cancellationToken);
        if (application is null)
        {
            _logger.LogWarning("Attempted to delete application {ApplicationId} but it does not exist.", applicationId);
            return false;
        }

        if (!IsApplicantEditable(application))
        {
            throw new InvalidOperationException($"Only draft applications can be deleted. Application {applicationId} is currently in status {application.StatusId}.");
        }

        var deleted = await _repository.DeleteAsync(applicationId, cancellationToken);
        if (deleted)
        {
            _logger.LogInformation("Application {ApplicationId} deleted.", applicationId);
        }

        return deleted;
    }

    private static string ResolveDocumentsRoot(FileStorageOptions? options)
    {
        var configured = options?.DocumentsRoot;
        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = Path.Combine("uploads", "documents");
        }

        return Path.IsPathRooted(configured)
            ? configured
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configured));
    }

    private static string BuildRelativeStoragePath(Guid applicationId, string fileName)
    {
        return Path.Combine(RegistrationDocumentsFolder, applicationId.ToString(), fileName);
    }

    private string GetAbsolutePath(string relativePath)
    {
        var normalized = NormalizeRelativePath(relativePath);
        var sanitized = normalized.Replace('/', Path.DirectorySeparatorChar);
        return Path.Combine(_documentsRoot, sanitized);
    }

    private static string NormalizeRelativePath(string relativePath)
    {
        return relativePath.Replace('\\', '/').TrimStart('/');
    }

    private static string SanitizeFileName(string fileName)
    {
        var sanitized = Path.GetFileName(string.IsNullOrWhiteSpace(fileName) ? $"document_{DateTime.UtcNow.Ticks}" : fileName);
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            sanitized = sanitized.Replace(invalidChar, '_');
        }

        return sanitized;
    }

    private void TryDeletePhysicalFile(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        try
        {
            var absolutePath = GetAbsolutePath(relativePath);
            if (File.Exists(absolutePath))
            {
                File.Delete(absolutePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete document file at {RelativePath}", relativePath);
        }
    }

    private static bool IsApplicantEditable(ApplicationRegistration application)
    {
        if (application.StatusId == ApplicationStatusConstants.Draft)
        {
            return true;
        }

        return string.Equals(
            application.CurrentStatusCode,
            WorkflowStatusCodes.ReturnedApplicant,
            StringComparison.OrdinalIgnoreCase);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // v2 – 7-Step Registration Methods
    // ══════════════════════════════════════════════════════════════════════════

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return value;
        return value.Length <= maxLength ? value : value.Substring(0, maxLength);
    }

    public async Task<ApplicationRegistrationSummaryDto> SaveCommonFieldsAsync(
        ApplicationCommonFieldsRequestDto request,
        CancellationToken cancellationToken)
    {
        var commonFields = new Models.ApplicationCommonFields
        {
            ApplicationId              = request.ApplicationId ?? Guid.Empty,
            CooperativeSocietyName     = request.CooperativeSocietyName,
            LocalLangaugeSocietyName   = request.LocalLangaugeSocietyName,
            RegistrationAuthoritieId   = request.RegistrationAuthoritieId,
            ReferenceYear              = request.ReferenceYear,
            DateRegistration           = request.DateRegistration,
            RegistrationNumber         = request.RegistrationNumber,
            CooperativeSocietyTypeId   = request.CooperativeSocietyTypeId,
            AreaOfOperationId          = request.AreaOfOperationId,
            WaterBodyTypeId            = request.WaterBodyTypeId,
            SectorOfOperationType      = request.SectorOfOperationType,
            SectorOfOperation          = request.SectorOfOperation,
            FunctionalStatus           = request.FunctionalStatus,
            LocationOfHeadQuarter      = request.LocationOfHeadQuarter,
            StateCode                  = request.StateCode,
            DistrictCode               = request.DistrictCode,
            BlockCode                  = request.BlockCode,
            GramPanchayatCode          = request.GramPanchayatCode,
            IsCoastal                  = request.IsCoastal,
            VillageCode                = request.VillageCode,
            UrbanLocalBodyTypeCode     = request.UrbanLocalBodyTypeCode,
            UrbanLocalBodyCode         = request.UrbanLocalBodyCode,
            LocalityWardCode           = request.LocalityWardCode,
            Pincode                    = request.Pincode,
            FullAddress                = request.FullAddress,
            ContactPerson              = request.ContactPerson,
            Designation                = request.Designation,
            Mobile                     = Truncate(request.Mobile, 15),
            Landline                   = Truncate(request.Landline, 17),
            Email                      = request.Email,
            MembersOfSociety           = request.MembersOfSociety,
            FinancialAudit             = request.FinancialAudit,
            AuditCompleteYear          = request.AuditCompleteYear,
            CategoryAudit              = request.CategoryAudit,
            IsProfitMaking             = request.IsProfitMaking,
            AnnualTurnover             = request.AnnualTurnover,
            AnnualLoss                 = request.AnnualLoss,
            IsDividendPaid             = request.IsDividendPaid,
            DividendRate               = request.DividendRate,
            OperationAreaLocation      = request.OperationAreaLocation,
            BankType                   = Truncate(request.BankType, 10),
            CooperativeSocietyBankId   = Truncate(request.CooperativeSocietyBankId, 150),
            OtherBank                  = request.OtherBank,
            CooperativeId              = Truncate(request.CooperativeId, 40),
            PacsId                     = Truncate(request.PacsId, 40),
            PanNo                      = Truncate(request.PanNo, 12),
            GstNo                      = Truncate(request.GstNo, 40),
            HowManyBranches            = request.HowManyBranches,
            FullTimeSecretary          = Truncate(request.FullTimeSecretary, 3),
            MobileNumberOfSecretary    = Truncate(request.MobileNumberOfSecretary, 15),
            AlternateContactNoForPacs  = Truncate(request.AlternateContactNoForPacs, 15),
            IsAffiliatedUnion          = request.IsAffiliatedUnion,
            AffiliatedUnionLevel       = Truncate(request.AffiliatedUnionLevel, 255),
            AffiliatedUnionName        = Truncate(request.AffiliatedUnionName, 255),
            MemberMaleGeneral          = request.MemberMaleGeneral,
            MemberMaleSc               = request.MemberMaleSc,
            MemberMaleSt               = request.MemberMaleSt,
            MemberMaleObc              = request.MemberMaleObc,
            MemberFemaleGeneral        = request.MemberFemaleGeneral,
            MemberFemaleSc             = request.MemberFemaleSc,
            MemberFemaleSt             = request.MemberFemaleSt,
            MemberFemaleObc            = request.MemberFemaleObc,
            MemberTransGeneral         = request.MemberTransGeneral,
            MemberTransSc              = request.MemberTransSc,
            MemberTransSt              = request.MemberTransSt,
            MemberTransObc             = request.MemberTransObc
        };


        var application = await _repository.UpsertCommonFieldsAsync(
            commonFields, request.ApplicantUserId, request.UpdatedByUserId, cancellationToken);

        _logger.LogInformation("Common Details saved for application {ApplicationId}", application.ApplicationId);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<ApplicationRegistrationSummaryDto> SaveSocietyFormDataAsync(
        ApplicationSocietyFormDataRequestDto request,
        CancellationToken cancellationToken)
    {
        var formData = new Models.ApplicationSocietyFormData
        {
            ApplicationId   = request.ApplicationId,
            SocietyTypeId   = request.SocietyTypeId,
            SocietyTypeCode = request.SocietyTypeCode,
            FormData        = request.FormData.GetRawText(),
            UpdatedBy       = request.UpdatedByUserId,
            UpdatedOn       = DateTime.UtcNow
        };

        var application = await _repository.UpsertSocietyFormDataAsync(formData, cancellationToken);
        _logger.LogInformation("Society form data saved for application {ApplicationId} (type: {SocietyType})",
            application.ApplicationId, request.SocietyTypeCode);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<PaymentStatusDto> InitiateProcessingFeeAsync(
        InitiatePaymentRequestDto request,
        CancellationToken cancellationToken)
    {
        var existing = await _repository.GetPaymentAsync(
            request.ApplicationId, PaymentTypes.ProcessingFee, cancellationToken);

        if (existing is not null && existing.PaymentStatus == PaymentStatuses.Success)
        {
            return MapPaymentToDto(existing);
        }

        var payment = new Models.ApplicationPaymentLog
        {
            PaymentId     = Guid.NewGuid(),
            ApplicationId = request.ApplicationId,
            PaymentType   = PaymentTypes.ProcessingFee,
            Amount        = 600,   // Fixed processing fee
            PaymentStatus = PaymentStatuses.Pending,
            PaymentMethod = request.PaymentMethod,
            Gateway       = request.Gateway,
            GatewayOrderId = request.GatewayOrderId,
            InitiatedBy   = request.InitiatedByUserId,
            InitiatedOn   = DateTime.UtcNow
        };

        var saved = await _repository.SavePaymentAsync(payment, cancellationToken);
        _logger.LogInformation("Processing fee initiated for application {ApplicationId}", request.ApplicationId);
        return MapPaymentToDto(saved);
    }

    public async Task<PaymentStatusDto> InitiateRegistrationFeeAsync(
        InitiatePaymentRequestDto request,
        CancellationToken cancellationToken)
    {
        // Validate: processing fee must be paid first
        var processingFee = await _repository.GetPaymentAsync(
            request.ApplicationId, PaymentTypes.ProcessingFee, cancellationToken);

        if (processingFee is null || processingFee.PaymentStatus != PaymentStatuses.Success)
        {
            throw new Exceptions.BadRequestException(
                "Processing fee (Rs 600) must be paid before initiating registration fee payment.");
        }

        // Validate: application must be in DR-approved status
        var application = await _repository.GetAsync(request.ApplicationId, cancellationToken);
        if (application is null)
        {
            throw new Exceptions.NotFoundException($"Application {request.ApplicationId} not found.");
        }

        const string approvedPendingRegFeeStatus = "APPROVED_PENDING_REG_FEE";
        if (!string.Equals(application.CurrentStatusCode, approvedPendingRegFeeStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new Exceptions.ConflictException(
                $"Registration fee can only be paid after DR approval. Current status: '{application.CurrentStatusCode}'.");
        }

        // Get registration fee from applicable act (or fee detail)
        decimal regFee = application.FeeDetail?.CalculatedRegistrationFee ?? 0;

        var payment = new Models.ApplicationPaymentLog
        {
            PaymentId     = Guid.NewGuid(),
            ApplicationId = request.ApplicationId,
            PaymentType   = PaymentTypes.RegistrationFee,
            Amount        = regFee,
            PaymentStatus = PaymentStatuses.Pending,
            PaymentMethod = request.PaymentMethod,
            Gateway       = request.Gateway,
            GatewayOrderId = request.GatewayOrderId,
            InitiatedBy   = request.InitiatedByUserId,
            InitiatedOn   = DateTime.UtcNow
        };

        var saved = await _repository.SavePaymentAsync(payment, cancellationToken);
        _logger.LogInformation("Registration fee (Rs {Amount}) initiated for application {ApplicationId}",
            regFee, request.ApplicationId);
        return MapPaymentToDto(saved);
    }

    public async Task<PaymentStatusDto> ConfirmPaymentAsync(
        ConfirmPaymentRequestDto request,
        CancellationToken cancellationToken)
    {
        var confirmed = await _repository.ConfirmPaymentAsync(
            request.ApplicationId,
            request.PaymentType,
            request.TransactionId,
            request.GatewayResponse,
            request.ConfirmedByUserId,
            cancellationToken);

        _logger.LogInformation("{PaymentType} confirmed for application {ApplicationId} (txId: {TxId})",
            request.PaymentType, request.ApplicationId, request.TransactionId);
        return MapPaymentToDto(confirmed);
    }

    public async Task<ApplicationPaymentSummaryDto> GetPaymentSummaryAsync(
        Guid applicationId,
        CancellationToken cancellationToken)
    {
        var processingFee   = await _repository.GetPaymentAsync(applicationId, PaymentTypes.ProcessingFee, cancellationToken);
        var registrationFee = await _repository.GetPaymentAsync(applicationId, PaymentTypes.RegistrationFee, cancellationToken);
        var application     = await _repository.GetAsync(applicationId, cancellationToken);

        const string approvedPendingStatus = "APPROVED_PENDING_REG_FEE";
        var regFeeUnlocked = string.Equals(
            application?.CurrentStatusCode,
            approvedPendingStatus,
            StringComparison.OrdinalIgnoreCase);

        return new ApplicationPaymentSummaryDto
        {
            ProcessingFeePaid       = processingFee?.PaymentStatus == PaymentStatuses.Success,
            ProcessingFeeAmount     = 600,
            ProcessingFeeTransactionId = processingFee?.TransactionId,
            RegistrationFeePaid     = registrationFee?.PaymentStatus == PaymentStatuses.Success,
            RegistrationFeeAmount   = registrationFee?.Amount ?? application?.FeeDetail?.CalculatedRegistrationFee ?? 0,
            RegistrationFeeTransactionId = registrationFee?.TransactionId,
            RegistrationFeeUnlocked = regFeeUnlocked
        };
    }

    private static PaymentStatusDto MapPaymentToDto(Models.ApplicationPaymentLog log) => new()
    {
        PaymentId     = log.PaymentId,
        ApplicationId = log.ApplicationId,
        PaymentType   = log.PaymentType,
        Amount        = log.Amount,
        PaymentStatus = log.PaymentStatus,
        PaymentMethod = log.PaymentMethod,
        TransactionId = log.TransactionId,
        Gateway       = log.Gateway,
        InitiatedOn   = log.InitiatedOn,
        CompletedOn   = log.CompletedOn
    };
}
