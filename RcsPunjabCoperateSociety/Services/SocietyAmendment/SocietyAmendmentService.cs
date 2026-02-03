using System.Data;
using RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Requests;
using RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Responses;
using RcsPunjabCoperateSociety.Repositories.SocietyAmendment;
using RcsPunjabCoperateSociety.Models.SocietyAmendment;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http;

using SocietyAmendmentModel =
    RcsPunjabCoperateSociety.Models.SocietyAmendment.SocietyAmendment;

namespace RcsPunjabCoperateSociety.Services.SocietyAmendment
{
    public class SocietyAmendmentService : ISocietyAmendmentService
    {
        private readonly IDbConnection _connection;
        private readonly ISocietyAmendmentRepository _repository;
        private readonly ISocietyAmendmentDocumentRepository _documentRepository;
        private readonly Authorization.Common.Authorization.IPermissionApiClient _permissionClient;
        private readonly ILogger<SocietyAmendmentService> _logger;

        public SocietyAmendmentService(
            IDbConnection connection,
            ISocietyAmendmentRepository repository,
            ISocietyAmendmentDocumentRepository documentRepository,
            Authorization.Common.Authorization.IPermissionApiClient permissionClient,
            ILogger<SocietyAmendmentService> logger)
        {
            _connection = connection;
            _repository = repository;
            _documentRepository = documentRepository;
            _permissionClient = permissionClient;
            _logger = logger;
        }

       
        // SINGLE ENTRY POINT (DRAFT + WORKFLOW)
        
        public async Task<Guid> SaveAndExecuteAsync(
            SaveDraftAmendmentRequestDto dto,
            Guid userId,
            Guid societyId)
        {
            if (_connection.State != ConnectionState.Open)
                _connection.Open();

            using var tx = _connection.BeginTransaction();

            try
            {
                Guid amendmentId;

                bool requiresDraftSave =
                    string.IsNullOrWhiteSpace(dto.ActionCode)
                    || dto.ActionCode == AmendmentAction.Save.ToDbString()
                    || dto.ActionCode == AmendmentAction.Submit.ToDbString()
                    || dto.ActionCode == AmendmentAction.Resubmit.ToDbString();

                if (requiresDraftSave)
                {
                    amendmentId = await SaveDraftInternalAsync(dto, userId, societyId);
                }
                else
                {
                    amendmentId = dto.AmendmentId
                        ?? throw new InvalidOperationException("AmendmentId is required.");
                }

                if (!string.IsNullOrWhiteSpace(dto.ActionCode)
                    && dto.ActionCode != AmendmentAction.Save.ToDbString())
                {
                    await ExecuteWorkflowInternalAsync(
                        amendmentId,
                        dto.ActionCode,
                        userId,
                        null,
                        tx);
                }

                tx.Commit();
                return amendmentId;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public async Task ExecuteWorkflowActionAsync(Guid amendmentId, string actionCode, Guid userId, string? remarks)
        {
            if (_connection.State != ConnectionState.Open)
                _connection.Open();

            using var tx = _connection.BeginTransaction();
            try
            {
                await ExecuteWorkflowInternalAsync(amendmentId, actionCode, userId, remarks, tx);
                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        
        // DRAFT SAVE (INSERT / UPDATE)
        
        private async Task<Guid> SaveDraftInternalAsync(
            SaveDraftAmendmentRequestDto dto,
            Guid userId,
            Guid societyId)
        {
            _logger.LogInformation("[SaveDraftInternal] Starting for amendment {AmendmentId}", dto.AmendmentId);
            SocietyAmendmentModel? existing = null;

            if (dto.AmendmentId.HasValue)
            {
                existing = await _repository.GetByIdAsync(dto.AmendmentId.Value);
                _logger.LogInformation("[SaveDraftInternal] Found existing amendment {AmendmentId}, Status={Status}, IsLocked={IsLocked}", 
                    existing?.AmendmentId, existing?.Status, existing?.IsLocked);
            }

            Guid amendmentId;

            if (existing != null)
            {
                if (existing.IsLocked)
                {
                    _logger.LogError("[SaveDraftInternal] Amendment {AmendmentId} is LOCKED. Cannot edit.", existing.AmendmentId);
                    throw new InvalidOperationException("Cannot edit locked amendment");
                }

                if (existing.Status != AmendmentStatus.Draft.ToDbString() 
                    && existing.Status != AmendmentStatus.Returned.ToDbString()
                    && existing.Status != "RETURNED")
                {
                    throw new InvalidOperationException($"Cannot edit amendment with status {existing.Status}");
                }

                existing.ExistingClauseText = dto.ExistingClauseText;
                existing.ProposedClauseText = dto.ProposedClauseText;
                existing.JustificationText = dto.JustificationText;
                existing.GeneralMeetingDate = dto.GeneralMeetingDate;
                existing.UpdatedBy = userId;
                existing.UpdatedAt = DateTime.UtcNow;

                await _repository.UpdateAmendmentAsync(existing, userId);
                amendmentId = existing.AmendmentId;
            }
            else
            {
                var newAmendment = new SocietyAmendmentModel
                {
                    AmendmentId = Guid.NewGuid(),
                    SocietyId = societyId,
                    ExistingClauseText = dto.ExistingClauseText,
                    ProposedClauseText = dto.ProposedClauseText,
                    JustificationText = dto.JustificationText,
                    GeneralMeetingDate = dto.GeneralMeetingDate,
                    Status = AmendmentStatus.Draft.ToDbString(),
                    IsLocked = false,
                    CreatedBy = userId,
                    CreatedAt = DateTime.UtcNow
                };

                amendmentId = await _repository.InsertAmendmentAsync(newAmendment);
            }

            // Process and save document files
            await ProcessDocumentsAsync(amendmentId, dto, userId);

            return amendmentId;
        }

        private async Task ProcessDocumentsAsync(
            Guid amendmentId,
            SaveDraftAmendmentRequestDto dto,
            Guid userId)
        {
            var uploadDirectory = Path.Combine("uploads", "amendments", amendmentId.ToString());
            Directory.CreateDirectory(uploadDirectory);

            // Process each document type
            if (dto.ResolutionPdf != null)
            {
                await SaveDocumentAsync(amendmentId, "RESOLUTION", dto.ResolutionPdf, uploadDirectory, userId);
            }

            if (dto.NoticePdf != null)
            {
                await SaveDocumentAsync(amendmentId, "NOTICE", dto.NoticePdf, uploadDirectory, userId);
            }

            if (dto.AmendmentPdf != null)
            {
                await SaveDocumentAsync(amendmentId, "AMENDMENT", dto.AmendmentPdf, uploadDirectory, userId);
            }

            if (dto.Rule10Certificate != null)
            {
                await SaveDocumentAsync(amendmentId, "RULE10_CERT", dto.Rule10Certificate, uploadDirectory, userId);
            }
        }

        private async Task SaveDocumentAsync(
            Guid amendmentId,
            string documentType,
            IFormFile file,
            string uploadDirectory,
            Guid userId)
        {
            // Deactivate existing documents of this type
            await _documentRepository.DeactivateAsync(amendmentId, documentType);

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
            var document = new SocietyAmendmentDocument
            {
                AmendmentId = amendmentId,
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

        // =========================================================
        // WORKFLOW EXECUTION
        
        private async Task ExecuteWorkflowInternalAsync(
            Guid amendmentId,
            string actionCode,
            Guid userId,
            string? remarks,
            IDbTransaction tx)
        {
            _logger.LogInformation("[ExecuteWorkflow] Starting workflow action {ActionCode} for amendment {AmendmentId}", actionCode, amendmentId);
            
            // 1. Lock Row & Get Real Status
            var currentStatus = await _repository.GetStatusForUpdateAsync(amendmentId, tx)
                 ?? throw new InvalidOperationException("Amendment not found.");
            
            _logger.LogInformation("[ExecuteWorkflow] Current status: {CurrentStatus}", currentStatus);

            // [VALIDATION] Returned amendments must be RESUBMITTED, not SUBMITTED
            if (currentStatus == AmendmentStatus.Returned.ToDbString() 
                && actionCode == AmendmentAction.Submit.ToDbString())
            {
                throw new InvalidOperationException("Returned amendments must be resubmitted using the Resubmit action.");
            }
            
            // 2. Resolve Status ID (Source of Truth)
            // If status is "DRAFT" or "RETURNED", we treat it as null (start of workflow) or specific start ID if needed.
            // For workflow actions, we need the ID of the current status to find valid transitions.
            // 2. Resolve Status ID (Source of Truth)
            // If status is "DRAFT" or "RETURNED", we treat it as null (start of workflow) or specific start ID if needed.
            // For workflow actions, we need the ID of the current status to find valid transitions.
            
            // PRIORITY: Check Workflow History first (The "Smart" Status)
            int? fromStatusId = await _repository.GetCurrentWorkflowStatusIdAsync(amendmentId, tx);
            
            if (fromStatusId == null || fromStatusId == 0)
            {
                // Fallback: If no history (Fresh DRAFT), use status string mapping
                if (currentStatus == AmendmentStatus.Draft.ToDbString())
                {
                    // Explicitly map DRAFT for fresh applications so they aren't "NULL" (Start)
                    // This allows differentiating DRAFT (Submit) vs RETURNED (Resubmit)
                     _logger.LogInformation("[ExecuteWorkflow] Mapping Fresh DRAFT status to workflow status 'DRAFT'");
                     fromStatusId = await _repository.GetWorkflowStatusIdByCodeAsync("DRAFT", tx);
                }
                else
                {
                     var lookupStatus = currentStatus switch
                     {
                         "RETURNED" => "AMEND_RETURNED_SOCIETY",
                         "SUBMITTED" => "AMEND_AR_PENDING", 
                         _ => currentStatus 
                     };
    
                     _logger.LogInformation("[ExecuteWorkflow] Mapping status '{CurrentStatus}' to workflow status '{LookupStatus}'", 
                         currentStatus, lookupStatus);
    
                     fromStatusId = await _repository.GetWorkflowStatusIdByCodeAsync(lookupStatus, tx);
                }
            }

            // 3. Get Valid Action for this Transition
            var action = await _repository.GetWorkflowActionAsync(actionCode, fromStatusId, tx);

            // 4. Strict Security Check
            if (string.IsNullOrEmpty(action.PermissionKey))
            {
                throw new InvalidOperationException($"Security Configuration Error: Action '{actionCode}' has no assigned permission.");
            }

            var hasPermission = await _permissionClient.HasPermissionAsync(userId, action.PermissionKey);
            if (!hasPermission)
            {
                throw new UnauthorizedAccessException($"User does not have permission to execute action: {actionCode}");
            }

            // 5. Remarks Validation
            if (action.RemarksRequired && string.IsNullOrWhiteSpace(remarks))
            {
                throw new InvalidOperationException($"Remarks are required for action {actionCode}");
            }

            // 6. Logic (Locking, Dates, etc.)
            bool isLocked;
            DateTime? submittedAt = null;

            _logger.LogInformation("[ExecuteWorkflow] Step 6: Determining lock status for action {ActionCode}", actionCode);
            
            if (actionCode == AmendmentAction.Submit.ToDbString() || actionCode == AmendmentAction.Resubmit.ToDbString())
            {
                isLocked = true;
                submittedAt = DateTime.UtcNow;
                _logger.LogInformation("[ExecuteWorkflow] Action is SUBMIT/RESUBMIT → isLocked = TRUE");
            }
            else if (actionCode == AmendmentAction.Return.ToDbString())
            {
                isLocked = false;
                _logger.LogInformation("[ExecuteWorkflow] Action is RETURN → isLocked = FALSE");
            }
            else if (actionCode == AmendmentAction.Approve.ToDbString() || actionCode == AmendmentAction.Reject.ToDbString())
            {
                isLocked = true;
                _logger.LogInformation("[ExecuteWorkflow] Action is APPROVE/REJECT → isLocked = TRUE");
            }
            else
            {
                isLocked = false;
                _logger.LogInformation("[ExecuteWorkflow] Unknown action → isLocked = FALSE");
            }

            var businessStatus = ResolveBusinessStatus(actionCode);
            _logger.LogInformation("[ExecuteWorkflow] Resolved business status: {Status}, isLocked: {IsLocked}", businessStatus, isLocked);

            await _repository.UpdateStatusAsync(
                amendmentId,
                businessStatus,
                // isLocked,
                userId,
                submittedAt,
                tx);

            _logger.LogInformation("[ExecuteWorkflow] UpdateStatusAsync completed for amendment {AmendmentId}", amendmentId);

            await _repository.InsertWorkflowHistoryAsync(
                amendmentId,
                fromStatusId,
                action.ToStatusId,
                action.ActionId,
                userId,
                remarks,
                tx);
        }

        private static string ResolveBusinessStatus(string actionCode) =>
            actionCode switch
            {
                var code when code == AmendmentAction.Submit.ToDbString() => AmendmentStatus.Submitted.ToDbString(),
                var code when code == AmendmentAction.Resubmit.ToDbString() => AmendmentStatus.Submitted.ToDbString(),
                var code when code == AmendmentAction.Return.ToDbString() => AmendmentStatus.Draft.ToDbString(),
                var code when code == AmendmentAction.Approve.ToDbString() => AmendmentStatus.Approved.ToDbString(),
                var code when code == AmendmentAction.Reject.ToDbString() => AmendmentStatus.Rejected.ToDbString(),
                _ => throw new InvalidOperationException($"No business status mapped for action '{actionCode}'")
            };



        
        // READ APIs
        
        public async Task<AmendmentDetailResponseDto> GetByIdAsync(Guid amendmentId)
        {
            var a = await _repository.GetByIdAsync(amendmentId)
                ?? throw new InvalidOperationException("Amendment not found.");

            // Get latest remarks from workflow history
            var remarks = await _repository.GetLatestRemarksAsync(amendmentId);

            var response = new AmendmentDetailResponseDto
            {
                AmendmentId = a.AmendmentId,
                SocietyId = a.SocietyId,
                ExistingClauseText = a.ExistingClauseText,
                ProposedClauseText = a.ProposedClauseText,
                JustificationText = a.JustificationText,
                GeneralMeetingDate = a.GeneralMeetingDate,
                Status = a.Status,
                IsLocked = a.IsLocked,
                Remarks = remarks,
                CreatedAt = a.CreatedAt,
                SubmittedAt = a.SubmittedAt
            };

            // [Virtual Status Fix]
            // If the status is DRAFT (storage), but history implies RETURNED, tell the UI it is RETURNED.
            if (a.Status == AmendmentStatus.Draft.ToDbString())
            {
                // [Refactored] Use Repository method instead of inline SQL.
                var statusCode = await _repository.GetLatestWorkflowStatusCodeAsync(a.AmendmentId);

                if (statusCode == "AMEND_RETURNED_SOCIETY")
                {
                    response.Status = "RETURNED";
                }
            }

            return response;
        }

        public async Task<IEnumerable<AmendmentDetailResponseDto>> GetBySocietyAsync(Guid societyId)
        {
            var list = await _repository.GetBySocietyIdAsync(societyId);

            return list.Select(a => new AmendmentDetailResponseDto
            {
                AmendmentId = a.AmendmentId,
                SocietyId = a.SocietyId,
                Status = a.Status,
                IsLocked = a.IsLocked,
                CreatedAt = a.CreatedAt,
                SubmittedAt = a.SubmittedAt
            });
        }

        public async Task<IEnumerable<AmendmentDocumentResponseDto>> GetDocumentsAsync(Guid amendmentId)
        {
            var docs = await _documentRepository.GetByAmendmentIdAsync(amendmentId);

            return docs.Select(d => new AmendmentDocumentResponseDto
            {
                DocumentType = d.DocumentType,
                OriginalFileName = d.OriginalFileName,
                IsActive = d.IsActive,
                UploadedAt = d.UploadedAt
            });
        }

        public async Task<IEnumerable<SubmittedAmendmentListDto>> GetAllSubmittedAsync()
        {
            var amendments = await _repository.GetAllSubmittedAsync();

            return amendments.Select(a => new SubmittedAmendmentListDto
            {
                AmendmentId = a.AmendmentId,
                SocietyId = a.SocietyId,
                Status = a.Status
            });
        }
        public async Task<(byte[]? Bytes, string ContentType, string FileName)> GetDocumentBytesAsync(Guid amendmentId, string documentType)
        {
            var doc = await _documentRepository.GetByTypeAsync(amendmentId, documentType);
            if (doc == null || !System.IO.File.Exists(doc.FilePath))
            {
                return (null, string.Empty, string.Empty);
            }

            var bytes = await System.IO.File.ReadAllBytesAsync(doc.FilePath);
            return (bytes, doc.MimeType, doc.OriginalFileName);
        }
    }
}
