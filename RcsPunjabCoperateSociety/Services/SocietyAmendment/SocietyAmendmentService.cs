using System.Data;
using RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Requests;
using RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Responses;
using RcsPunjabCoperateSociety.Repositories.SocietyAmendment;
using RcsPunjabCoperateSociety.Models.SocietyAmendment;
using Microsoft.Extensions.Logging;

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

        // =========================================================
        // SINGLE ENTRY POINT (DRAFT + WORKFLOW)
        
        public async Task<Guid> SaveAndExecuteAsync(
            SaveDraftAmendmentRequestDto dto,
            Guid userId)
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
                    amendmentId = await SaveDraftInternalAsync(dto, userId);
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
                        dto.Remarks,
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

        // =========================================================
        // DRAFT SAVE (INSERT / UPDATE)
        
        private async Task<Guid> SaveDraftInternalAsync(
            SaveDraftAmendmentRequestDto dto,
            Guid userId)
        {
            _logger.LogInformation("[SaveDraftInternal] Starting for amendment {AmendmentId}", dto.AmendmentId);
            SocietyAmendmentModel? existing = null;

            if (dto.AmendmentId.HasValue)
            {
                existing = await _repository.GetByIdAsync(dto.AmendmentId.Value);
                _logger.LogInformation("[SaveDraftInternal] Found existing amendment {AmendmentId}, Status={Status}, IsLocked={IsLocked}", 
                    existing?.AmendmentId, existing?.Status, existing?.IsLocked);
            }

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
                return existing.AmendmentId;
            }
            else
            {
                var newAmendment = new SocietyAmendmentModel
                {
                    AmendmentId = Guid.NewGuid(),
                    SocietyId = dto.SocietyId,
                    ExistingClauseText = dto.ExistingClauseText,
                    ProposedClauseText = dto.ProposedClauseText,
                    JustificationText = dto.JustificationText,
                    GeneralMeetingDate = dto.GeneralMeetingDate,
                    Status = AmendmentStatus.Draft.ToDbString(),
                    IsLocked = false,
                    CreatedBy = userId,
                    CreatedAt = DateTime.UtcNow
                };

                return await _repository.InsertAmendmentAsync(newAmendment);
            }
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
            
            // 2. Resolve Status ID (Source of Truth)
            // If status is "DRAFT" or "RETURNED", we treat it as null (start of workflow) or specific start ID if needed.
            // For workflow actions, we need the ID of the current status to find valid transitions.
            int? fromStatusId = null;
            if (currentStatus != AmendmentStatus.Draft.ToDbString())
            {
                 // Map business status to workflow status code
                 var lookupStatus = currentStatus switch
                 {
                     "RETURNED" => "AMEND_RETURNED_SOCIETY",
                     "SUBMITTED" => "AMEND_AR_PENDING", // Map business status to workflow status
                     _ => currentStatus // Use as-is if already a workflow status
                 };

                 _logger.LogInformation("[ExecuteWorkflow] Mapping status '{CurrentStatus}' to workflow status '{LookupStatus}'", 
                     currentStatus, lookupStatus);

                 // We need to find the ID for this status code.
                 // Assuming AmendmentStatus.* values map to status_code in DB.
                 fromStatusId = await _repository.GetWorkflowStatusIdByCodeAsync(lookupStatus, tx);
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
                isLocked,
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
                var code when code == AmendmentAction.Return.ToDbString() => AmendmentStatus.Returned.ToDbString(),
                var code when code == AmendmentAction.Approve.ToDbString() => AmendmentStatus.Approved.ToDbString(),
                var code when code == AmendmentAction.Reject.ToDbString() => AmendmentStatus.Rejected.ToDbString(),
                _ => throw new InvalidOperationException($"No business status mapped for action '{actionCode}'")
            };



        
        // READ APIs
        
        public async Task<AmendmentDetailResponseDto> GetByIdAsync(Guid amendmentId)
        {
            var a = await _repository.GetByIdAsync(amendmentId)
                ?? throw new InvalidOperationException("Amendment not found.");

            return new AmendmentDetailResponseDto
            {
                AmendmentId = a.AmendmentId,
                SocietyId = a.SocietyId,
                ExistingClauseText = a.ExistingClauseText,
                ProposedClauseText = a.ProposedClauseText,
                JustificationText = a.JustificationText,
                GeneralMeetingDate = a.GeneralMeetingDate,
                Status = a.Status,
                IsLocked = a.IsLocked,
                CreatedAt = a.CreatedAt,
                SubmittedAt = a.SubmittedAt
            };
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
    }
}
