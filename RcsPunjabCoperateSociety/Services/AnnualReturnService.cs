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
using RcsPunjabCoperateSociety.Services.Interfaces;
using RcsPunjabCoperateSociety.Models.Workflow;

namespace RcsPunjabCoperateSociety.Services.AnnualReturn
{
    public class AnnualReturnService : IAnnualReturnService
    {
        private readonly IDbConnection _connection;
        private readonly IAnnualReturnRepository _repository;
        private readonly IAnnualReturnDocumentRepository _documentRepository;
        private readonly Authorization.Common.Authorization.IPermissionApiClient _permissionClient;
        private readonly IWorkflowCasesRepository _workflowCasesRepository;
        private readonly IWorkflowCasesService _workflowService;
        private readonly ILogger<AnnualReturnService> _logger;

        public AnnualReturnService(
            IDbConnection connection,
            IAnnualReturnRepository repository,
            IAnnualReturnDocumentRepository documentRepository,
            Authorization.Common.Authorization.IPermissionApiClient permissionClient,
            IWorkflowCasesRepository workflowCasesRepository,
            IWorkflowCasesService workflowService,
            ILogger<AnnualReturnService> logger)
        {
            _connection = connection;
            _repository = repository;
            _documentRepository = documentRepository;
            _permissionClient = permissionClient;
            _workflowCasesRepository = workflowCasesRepository;
            _workflowService = workflowService;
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
                // The transaction is now handled within the specific action blocks if needed.

                // 1. Always save the draft first (creates or updates the record)
                var societyId = await _repository.GetSocietyIDByUserID(dto);
                if (societyId == Guid.Empty)
                {
                    throw new InvalidOperationException("Society not found");
                }
                var annualReturnId = await SaveDraftInternalAsync(dto, userId, societyId);

                // 2. Handle Workflow Actions
                if (!string.IsNullOrWhiteSpace(dto.ActionCode) && !dto.ActionCode.Equals("SAVE", StringComparison.OrdinalIgnoreCase))
                {
                    if (dto.ActionCode == WorkflowActionKeys.AnnualReturnSubmit || dto.ActionCode.ToUpper() == "SUBMIT")
                    {
                        // using var tx = _connection.BeginTransaction();
                        try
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
                                WorkflowStatusCodes.AnnualReturnFiled, // Status
                                true,        // IsLocked
                                userId,
                                DateTime.UtcNow, // SubmittedAt
                                tx);

                            await _workflowCasesRepository.RecordWorkflowHistoryAsync(
                                _connection,
                                tx,
                                annualReturnId,
                                WorkflowStatusCodes.AnnualReturnDraft,      // Old Status
                                WorkflowStatusCodes.AnnualReturnFiled,         // New Status
                                userId,
                                "Annual Return Submitted by Society",
                                "ANNUAL_RETURN"
                            // WorkflowModuleCodes.AnnualReturn  // Module Code
                            );

                            tx.Commit();
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                    else
                    {
                        // DELEGATE TO GENERIC WORKFLOW SERVICE FOR ALL OTHER ACTIONS
                        var workflowRequest = new RcsPunjabCoperateSociety.DTOs.WorkflowActionRequestDto
                        {
                            Action = dto.ActionCode,
                            // Module = WorkflowModuleCodes.AnnualReturn,
                            Module = "ANNUAL_RETURN",
                            Remarks = dto.Remarks
                        };

                        // We close the connection before calling generic service as it might open its own
                        if (_connection.State == ConnectionState.Open) _connection.Close();

                        await _workflowService.PerformActionAsync(annualReturnId, workflowRequest, CancellationToken.None);
                    }
                }

                return annualReturnId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in SaveAndExecuteAsync");
                throw;
            }
        }


        // DRAFT SAVE (INSERT / UPDATE)

        public async Task<Guid> SaveDraftInternalAsync(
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

                if (existing.Status != WorkflowStatusCodes.AnnualReturnDraft && existing.Status != WorkflowStatusCodes.AnnualReturnReturnedCorrection)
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
                    Status = WorkflowStatusCodes.AnnualReturnDraft,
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

        public async Task ProcessDocumentsAsync(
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

        public async Task SaveDocumentAsync(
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
                UpdatedAt = a.UpdatedAt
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
