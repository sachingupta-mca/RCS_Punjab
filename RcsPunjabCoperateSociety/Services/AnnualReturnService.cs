using System.Data;
using RcsPunjabCoperateSociety.DTOs.AnnualReturn;
using RcsPunjabCoperateSociety.DTOs.AnnualReturn.Responses;
using RcsPunjabCoperateSociety.Repositories.AnnualReturn;
using RcsPunjabCoperateSociety.Models.AnnualReturn;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http;

using AnnualReturnModel =
    RcsPunjabCoperateSociety.Models.AnnualReturn.AnnualReturn;

using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Services.AnnualReturn
{
    public class AnnualReturnService : IAnnualReturnService
    {
        private readonly IDbConnection _connection;
        private readonly IAnnualReturnRepository _repository;
        private readonly IAnnualReturnDocumentRepository _documentRepository;
        private readonly Authorization.Common.Authorization.IPermissionApiClient _permissionClient;
        private readonly ILogger<AnnualReturnService> _logger;

        public AnnualReturnService(
            IDbConnection connection,
            IAnnualReturnRepository repository,
            IAnnualReturnDocumentRepository documentRepository,
            Authorization.Common.Authorization.IPermissionApiClient permissionClient,
            ILogger<AnnualReturnService> logger)
        {
            _connection = connection;
            _repository = repository;
            _documentRepository = documentRepository;
            _permissionClient = permissionClient;
            _logger = logger;
        }

       
        // SINGLE ENTRY POINT (DRAFT + WORKFLOW)
        
        public async Task<Guid> SaveAndExecuteAsync(
            SaveAnnualReturnRequestDto dto,
            Guid userId)
        {
            if (_connection.State != ConnectionState.Open)
                _connection.Open();

            // Validation: Fetch existing documents before transaction to avoid conflicts
            var existingDocs = dto.AnnualReturnId.HasValue
                ? await GetDocumentsAsync(dto.AnnualReturnId.Value)
                : Enumerable.Empty<AnnualReturnDocumentResponseDto>();

            using var tx = _connection.BeginTransaction();

            try
            {
                var societyId = await _repository.GetSocietyIDByUserID(dto);
                if(societyId == Guid.Empty)
                {
                    throw new InvalidOperationException("Society not found");
                }
                // 1. Always save the draft first (creates or updates the record)
                var annualReturnId = await SaveDraftInternalAsync(dto, userId, societyId);

                // 2. If action is SUBMIT, update status and lock
                if (!string.IsNullOrWhiteSpace(dto.ActionCode) && 
                    dto.ActionCode.ToUpper() == "SUBMIT")
                {
                    // Validation: Check for required documents
                    var required = new Dictionary<string, bool> {
                        { "ANNUAL_RETURN", dto.AnnualReturnPdf != null },
                        { "AUDITED_STATEMENT", dto.AuditedStatementPdf != null },
                        { "SURPLUS_DISPOSAL", dto.SurplusDisposalPdf != null },
                        { "LIST_OF_AMENDMENTS", dto.ListOfAmendmentsPdf != null },
                        { "DECLARATION_MEETING_AND_CONDUCT_OF_ELECTIONS", dto.DeclarationMeetingAndConductOfElectionsPdf != null },
                        { "MISAPPROPRIATION_OR_EMBEZZLEMENT_OF_FUNDS", dto.MisappropriationOrEmbezzlementOfFundsPdf != null },
                        { "ADMISSION_AND_TERMINATION_OF_MEMBERS", dto.AdmissionAndTerminationOfMembersPdf != null },
                        { "OTHER_INFORMATION", dto.OtherInformationPdf != null }
                    };
                    
                    var missing = required.Where(r => !r.Value && !existingDocs.Any(d => d.DocumentType == r.Key && d.IsActive))
                                          .Select(r => r.Key);
                    
                    if (missing.Any()) throw new InvalidOperationException($"Missing documents: {string.Join(", ", missing)}");
                    await _repository.UpdateStatusAsync(
                        annualReturnId,
                        "FILED", // Status
                        true,        // IsLocked
                        userId,
                        DateTime.UtcNow, // SubmittedAt
                        tx);
                }

                tx.Commit();
                return annualReturnId;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        
        // DRAFT SAVE (INSERT / UPDATE)
        
        private async Task<Guid> SaveDraftInternalAsync(
            SaveAnnualReturnRequestDto dto,
            Guid userId,
            Guid societyId)
        {
            _logger.LogInformation("[SaveDraftInternal] Starting for annual return {AnnualReturnId}", dto.AnnualReturnId);
            AnnualReturnModel? existing = null;

            if (dto.AnnualReturnId.HasValue)
            {
                existing = await _repository.GetAnnualReturnByIdAsync(dto.AnnualReturnId.Value);
                _logger.LogInformation("[SaveDraftInternal] Found existing annual return {AnnualReturnId}, Status={Status}, IsLocked={IsLocked}", 
                    existing?.AnnualReturnId, existing?.Status, existing?.IsLocked);
            }

            Guid annualReturnId;

            // Parse integers safely
            int.TryParse(dto.MembersAdmitted, out var membersAdmitted);
            int.TryParse(dto.MembersTerminated, out var membersTerminated);

            if (existing != null)
            {
                if (existing.IsLocked)
                {
                    _logger.LogError("[SaveDraftInternal] Annual Return {AnnualReturnId} is LOCKED. Cannot edit.", existing.AnnualReturnId);
                    throw new InvalidOperationException("Cannot edit locked annual return");
                }

                if (existing.Status != "PENDING_FILING" && existing.Status != "RETURNED_FOR_CORRECTION")
                {
                    // Allow save if status matches typical draft states. 
                    // Using string literals as requested simplification.
                }

                existing.FinancialYear = dto.FinancialYear;
                existing.MembersAdmitted = membersAdmitted;
                existing.MembersTerminated = membersTerminated;
                existing.DateOfAgm = dto.DateOfAgm;
                
                existing.UpdatedBy = userId;
                existing.UpdatedAt = DateTime.UtcNow;

                await _repository.UpdateAnnualReturnAsync(existing, userId);
                annualReturnId = existing.AnnualReturnId;
            }
            else
            {
                var newAnnualReturn = new AnnualReturnModel
                {
                    AnnualReturnId = Guid.NewGuid(),
                    SocietyId = societyId,
                    FinancialYear = dto.FinancialYear,
                    MembersAdmitted = membersAdmitted,
                    MembersTerminated = membersTerminated,
                    DateOfAgm = dto.DateOfAgm,
                    Status = "PENDING_FILING",
                    IsLocked = false,
                    CreatedBy = userId,
                    FiledAt = DateTime.UtcNow
                };

                annualReturnId = await _repository.InsertAnnualReturnAsync(newAnnualReturn);
            }

            // Process and save document files
            await ProcessDocumentsAsync(annualReturnId, dto, userId);

            return annualReturnId;
        }

        private async Task ProcessDocumentsAsync(
            Guid annualReturnId,
            SaveAnnualReturnRequestDto dto,
            Guid userId)
        {
            var uploadDirectory = Path.Combine("uploads", "annualreturns", annualReturnId.ToString());
            Directory.CreateDirectory(uploadDirectory);

            // Process each document type
            if (dto.AnnualReturnPdf != null)
            {
                await SaveDocumentAsync(annualReturnId, "ANNUAL_RETURN", dto.AnnualReturnPdf, uploadDirectory, userId);
            }

            if (dto.AuditedStatementPdf != null)
            {
                await SaveDocumentAsync(annualReturnId, "AUDITED_STATEMENT", dto.AuditedStatementPdf, uploadDirectory, userId);
            }

            if (dto.SurplusDisposalPdf != null)
            {
                await SaveDocumentAsync(annualReturnId, "SURPLUS_DISPOSAL", dto.SurplusDisposalPdf, uploadDirectory, userId);
            }

            if (dto.ListOfAmendmentsPdf != null)
            {
                await SaveDocumentAsync(annualReturnId, "LIST_OF_AMENDMENTS", dto.ListOfAmendmentsPdf, uploadDirectory, userId);
            }

            if (dto.DeclarationMeetingAndConductOfElectionsPdf != null)
            {
                await SaveDocumentAsync(annualReturnId, "DECLARATION_MEETING_AND_CONDUCT_OF_ELECTIONS", dto.DeclarationMeetingAndConductOfElectionsPdf, uploadDirectory, userId);
            }

            if (dto.MisappropriationOrEmbezzlementOfFundsPdf != null)
            {
                await SaveDocumentAsync(annualReturnId, "MISAPPROPRIATION_OR_EMBEZZLEMENT_OF_FUNDS", dto.MisappropriationOrEmbezzlementOfFundsPdf, uploadDirectory, userId);
            }

            if (dto.AdmissionAndTerminationOfMembersPdf != null)
            {
                await SaveDocumentAsync(annualReturnId, "ADMISSION_AND_TERMINATION_OF_MEMBERS", dto.AdmissionAndTerminationOfMembersPdf, uploadDirectory, userId);
            }

            if (dto.OtherInformationPdf != null)
            {
                await SaveDocumentAsync(annualReturnId, "OTHER_INFORMATION", dto.OtherInformationPdf, uploadDirectory, userId);
            }
        }

        private async Task SaveDocumentAsync(
            Guid annualReturnId,
            string documentType,
            IFormFile file,
            string uploadDirectory,
            Guid userId)
        {
            // Deactivate existing documents of this type
            await _documentRepository.DeactivateAsync(annualReturnId, documentType);

            // Generate unique filename
            var fileExtension = Path.GetExtension(file.FileName);
            var storedFileName = $"{documentType}_{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(uploadDirectory, storedFileName);

            // Save file to disk
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Save to database
            var document = new AnnualReturnDocument
            {
                AnnualReturnId = annualReturnId,
                DocumentType = documentType,
                OriginalFileName = file.FileName,
                StoredFileName = storedFileName,
                FilePath = filePath,
                MimeType = file.ContentType,
                FileSize = file.Length,
                UploadedBy = userId
            };

            await _documentRepository.InsertAsync(document);
        }

        
        // READ APIs
        
        public async Task<AnnualReturnResponseDto> GetByIdAsync(Guid annualReturnId)
        {
            var a = await _repository.GetAnnualReturnByIdAsync(annualReturnId)
                ?? throw new InvalidOperationException("Annual return not found.");

            return new AnnualReturnResponseDto
            {
                AnnualReturnId = a.AnnualReturnId,
                SocietyId = a.SocietyId,
                FinancialYear = a.FinancialYear,
                MembersAdmitted = a.MembersAdmitted,
                MembersTerminated = a.MembersTerminated,
                DateOfAgm = a.DateOfAgm,
                Status = a.Status,
                IsLocked = a.IsLocked,
                FiledAt = a.FiledAt,
                UpdatedAt = a.UpdatedAt
            };
        }

        public async Task<IEnumerable<AnnualReturnResponseDto>> GetBySocietyAsync(Guid societyId)
        {
            var list = await _repository.GetAnnualReturnBySocietyIdAsync(societyId);

            return list.Select(a => new AnnualReturnResponseDto
            {
                AnnualReturnId = a.AnnualReturnId,
                SocietyId = a.SocietyId,
                FinancialYear = a.FinancialYear,
                MembersAdmitted = a.MembersAdmitted,
                MembersTerminated = a.MembersTerminated,
                DateOfAgm = a.DateOfAgm,
                Status = a.Status,
                IsLocked = a.IsLocked,
                FiledAt = a.FiledAt,
                UpdatedAt   = a.UpdatedAt
            });
        }

        public async Task<IEnumerable<AnnualReturnDocumentResponseDto>> GetDocumentsAsync(Guid annualReturnId)
        {
            var docs = await _documentRepository.GetByAnnualReturnIdAsync(annualReturnId);

            return docs.Select(d => new AnnualReturnDocumentResponseDto
            {
                DocumentType = d.DocumentType,
                OriginalFileName = d.OriginalFileName,
                IsActive = d.IsActive,
                UploadedAt = d.UploadedAt
            });
        }

        public async Task<IEnumerable<SubmittedAnnualReturnListDto>> GetAllSubmittedAsync()
        {
            var amendments = await _repository.GetAllSubmittedAsync();

            return amendments.Select(a => new SubmittedAnnualReturnListDto
            {
                AnnualReturnId = a.AnnualReturnId,
                SocietyId = a.SocietyId,
                FinancialYear = a.FinancialYear,
                DateOfAgm = a.DateOfAgm,
                Status = a.Status,
                SubmittedAt = a.SubmittedAt
            });
        }
        public async Task<(byte[]? Bytes, string ContentType, string FileName)> GetDocumentBytesAsync(Guid annualReturnId, string documentType)
        {
            var doc = await _documentRepository.GetByTypeAsync(annualReturnId, documentType);
            if (doc == null || !System.IO.File.Exists(doc.FilePath))
            {
                return (null, string.Empty, string.Empty);
            }

            var bytes = await System.IO.File.ReadAllBytesAsync(doc.FilePath);
            return (bytes, doc.MimeType, doc.OriginalFileName);
        }
    }
}
