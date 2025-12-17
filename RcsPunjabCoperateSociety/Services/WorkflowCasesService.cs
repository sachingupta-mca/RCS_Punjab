using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Exceptions;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Models.Workflow;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class WorkflowCasesService : IWorkflowCasesService
{
    private readonly ConcurrentDictionary<Guid, WorkflowCaseState> _cases = new();
    private readonly IWorkflowCasesRepository _workflowRepository;
    private readonly ILogger<WorkflowCasesService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private readonly ConcurrentDictionary<string, int> _workflowStatusIdCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<(string ActionCode, int FromStatusId), int> _workflowActionIdCache = new();
    private bool _initialized;
    private static readonly HashSet<string> AllowedChecklistStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "pending",
        "verified",
        "query"
    };

    public WorkflowCasesService(
        IWorkflowCasesRepository workflowRepository,
        ILogger<WorkflowCasesService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _workflowRepository = workflowRepository;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        foreach (var seed in BuildSeedCases())
        {
            _cases.TryAdd(seed.Case.CaseId, new WorkflowCaseState(seed.Case, seed.Documents));
        }
    }

    public async Task<IReadOnlyCollection<WorkflowCaseSummaryDto>> GetInboxAsync(string? status, string? role, string? module, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        IEnumerable<WorkflowCaseSummaryDto> query = _cases.Values.Select(state => ToSummary(state.Detail));

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(item => string.Equals(item.CurrentStatus, status, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            query = query.Where(item => string.Equals(item.AssignedRole, role, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(module))
        {
            query = query.Where(item => string.Equals(item.Module, module, StringComparison.OrdinalIgnoreCase));
        }

        return query.ToList();
    }

    public async Task<WorkflowCaseDetailDto?> GetCaseAsync(Guid caseId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        if (!_cases.TryGetValue(caseId, out var state))
        {
            return null;
        }

        return CloneCase(state.Detail);
    }

    public async Task<WorkflowActionResponseDto> PerformActionAsync(Guid caseId, WorkflowActionRequestDto request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        if (!_cases.TryGetValue(caseId, out var state))
        {
            throw new WorkflowCaseNotFoundException(caseId);
        }

        if (!WorkflowMasterDefinitions.Actions.TryGetValue(request.Action, out var actionDefinition))
        {
            throw new WorkflowActionValidationException($"Unknown workflow action '{request.Action}'.");
        }

        var transitionPlan = BuildTransitionPlan(state, request, actionDefinition);
        await PersistWorkflowTransitionAsync(caseId, transitionPlan, cancellationToken);
        return ApplyTransition(state, transitionPlan);
    }

    public async Task<(string FileName, byte[] Content, string ContentType)?> GetDocumentAsync(string documentId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        foreach (var state in _cases.Values)
        {
            if (state.Documents.TryGetValue(documentId, out var document))
            {
                return (document.FileName, document.Content, document.ContentType);
            }
        }

        return null;
    }

    public async Task<WorkflowChecklistItemDto> UpdateChecklistItemAsync(
        Guid caseId,
        string itemId,
        WorkflowChecklistUpdateRequestDto request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(itemId))
        {
            throw new WorkflowActionValidationException("Checklist item identifier is required.");
        }

        if (request is null)
        {
            throw new WorkflowActionValidationException("Checklist update payload is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Status))
        {
            throw new WorkflowActionValidationException("Checklist status is required.");
        }

        var requestedStatus = request.Status.Trim();

        if (!AllowedChecklistStatuses.Contains(requestedStatus))
        {
            throw new WorkflowActionValidationException(
                $"Checklist status '{request.Status}' is invalid. Allowed values: pending, verified, query.");
        }

        if (!_cases.TryGetValue(caseId, out var state))
        {
            throw new WorkflowCaseNotFoundException(caseId);
        }

        lock (state.SyncLock)
        {
            var item = state.Detail.Checklist.FirstOrDefault(check =>
                string.Equals(check.Id, itemId, StringComparison.OrdinalIgnoreCase));

            if (item is null)
            {
                throw new WorkflowChecklistItemNotFoundException(caseId, itemId);
            }

            item.Status = requestedStatus;
            item.Remarks = request.Remarks;

            return new WorkflowChecklistItemDto
            {
                Id = item.Id,
                Label = item.Label,
                Status = item.Status,
                Remarks = item.Remarks
            };
        }
    }

    private WorkflowTransitionPlan BuildTransitionPlan(WorkflowCaseState state, WorkflowActionRequestDto request, WorkflowActionDefinition actionDefinition)
    {
        lock (state.SyncLock)
        {
            var currentStatus = state.Detail.CurrentStatus;
            if (!actionDefinition.FromStatuses.Contains(currentStatus, StringComparer.OrdinalIgnoreCase))
            {
                throw new WorkflowActionValidationException($"Action '{request.Action}' is not allowed from status '{currentStatus}'.");
            }

            if (actionDefinition.RequiresChecklist &&
                state.Detail.Checklist.Any(item => !string.Equals(item.Status, "verified", StringComparison.OrdinalIgnoreCase)))
            {
                throw new WorkflowActionValidationException("All checklist items must be verified before performing this action.");
            }

            string actorRole;
            try
            {
                actorRole = actionDefinition.GetActorRoleForStatus(currentStatus);
            }
            catch (InvalidOperationException ex)
            {
                throw new WorkflowActionValidationException(ex.Message);
            }

            var targetStatus = actionDefinition.ToStatus;
            var assignedRole = WorkflowMasterDefinitions.GetStatus(targetStatus).AssignedRole;
            var actorDisplayName = GetActorDisplayName(actorRole);
            var statusMessage = string.IsNullOrWhiteSpace(actionDefinition.StatusMessage)
                ? $"Status updated to {targetStatus}."
                : actionDefinition.StatusMessage;

            return new WorkflowTransitionPlan(
                request.Action,
                currentStatus,
                targetStatus,
                actorRole,
                actorDisplayName,
                assignedRole,
                statusMessage,
                request.Remarks,
                DateTime.UtcNow,
                $"evt-{Guid.NewGuid():N}",
                string.Equals(targetStatus, WorkflowStatusCodes.ReturnedApplicant, StringComparison.OrdinalIgnoreCase),
                string.Equals(request.Action, WorkflowActionKeys.Resubmit, StringComparison.OrdinalIgnoreCase));
        }
    }

    private WorkflowActionResponseDto ApplyTransition(WorkflowCaseState state, WorkflowTransitionPlan plan)
    {
        lock (state.SyncLock)
        {
            if (!string.Equals(state.Detail.CurrentStatus, plan.FromStatus, StringComparison.OrdinalIgnoreCase))
            {
                throw new WorkflowActionValidationException("Workflow case status changed. Refresh and try again.");
            }

            var historyRecord = new WorkflowHistoryEventDto
            {
                Id = plan.HistoryEventId,
                FromStatus = plan.FromStatus,
                ToStatus = plan.ToStatus,
                ActionBy = plan.ActorDisplayName,
                ActionRole = plan.ActorRole,
                ActionOn = plan.ActionOn,
                Remarks = plan.Remarks
            };

            state.Detail.Timeline.Add(historyRecord);
            state.Detail.CurrentStatus = plan.ToStatus;
            state.Detail.ForwardedBy = plan.ActorDisplayName;
            state.Detail.AssignedRole = plan.AssignedRole;

            if (plan.ResetFeeVerification)
            {
                state.Detail.FeeVerified = false;
            }

            if (plan.UpdateSubmittedOn)
            {
                state.Detail.SubmittedOn = plan.ActionOn;
            }

            return new WorkflowActionResponseDto
            {
                Case = CloneCase(state.Detail),
                StatusMessage = plan.StatusMessage
            };
        }
    }

    private async Task PersistWorkflowTransitionAsync(Guid caseId, WorkflowTransitionPlan plan, CancellationToken cancellationToken)
    {
        var fromStatusId = await GetWorkflowStatusIdAsync(plan.FromStatus, cancellationToken);
        var toStatusId = await GetWorkflowStatusIdAsync(plan.ToStatus, cancellationToken);
        var actionId = await GetWorkflowActionIdAsync(plan.ActionKey, fromStatusId, cancellationToken);
        var actorUserId = GetCurrentUserId();

        await _workflowRepository.PersistWorkflowTransitionAsync(
            caseId,
            plan,
            fromStatusId,
            toStatusId,
            actionId,
            actorUserId,
            cancellationToken);
    }

    private async Task<int> GetWorkflowStatusIdAsync(string statusCode, CancellationToken cancellationToken)
    {
        var normalized = NormalizeKey(statusCode);
        if (_workflowStatusIdCache.TryGetValue(normalized, out var cached))
        {
            return cached;
        }

        var statusId = await _workflowRepository.GetWorkflowStatusIdAsync(normalized, cancellationToken);
        _workflowStatusIdCache[normalized] = statusId;
        return statusId;
    }

    private async Task<int> GetWorkflowActionIdAsync(string actionCode, int fromStatusId, CancellationToken cancellationToken)
    {
        var normalizedActionCode = NormalizeKey(actionCode);
        var cacheKey = (normalizedActionCode, fromStatusId);
        if (_workflowActionIdCache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var actionId = await _workflowRepository.GetWorkflowActionIdAsync(normalizedActionCode, fromStatusId, cancellationToken);
        _workflowActionIdCache[cacheKey] = actionId;
        return actionId;
    }

    private Guid GetCurrentUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userIdClaim = user?.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim is null)
        {
            return Guid.Empty;
        }

        return Guid.TryParse(userIdClaim.Value, out var userId) ? userId : Guid.Empty;
    }

    private static string NormalizeKey(string value) => (value ?? string.Empty).ToUpperInvariant();

    private static WorkflowCaseSummaryDto ToSummary(WorkflowCaseDetailDto detail)
    {
        return new WorkflowCaseSummaryDto
        {
            CaseId = detail.CaseId,
            Module = detail.Module,
            SocietyName = detail.SocietyName,
            ProposedSocietyName = detail.ProposedSocietyName,
            TypeOfSociety = detail.TypeOfSociety,
            SubmittedOn = detail.SubmittedOn,
            CurrentStatus = detail.CurrentStatus,
            ForwardedBy = detail.ForwardedBy,
            AssignedRole = detail.AssignedRole,
            District = detail.District
        };
    }

    private static WorkflowCaseDetailDto CloneCase(WorkflowCaseDetailDto source)
    {
        return new WorkflowCaseDetailDto
        {
            CaseId = source.CaseId,
            Module = source.Module,
            SocietyName = source.SocietyName,
            ProposedSocietyName = source.ProposedSocietyName,
            TypeOfSociety = source.TypeOfSociety,
            AreaOfOperations = source.AreaOfOperations,
            District = source.District,
            ApplicantName = source.ApplicantName,
            ApplicantMobile = source.ApplicantMobile,
            ApplicantEmail = source.ApplicantEmail,
            ContactAddress = source.ContactAddress,
            SubmittedOn = source.SubmittedOn,
            CurrentStatus = source.CurrentStatus,
            ForwardedBy = source.ForwardedBy,
            AssignedRole = source.AssignedRole,
            FeeAmount = source.FeeAmount,
            FeeVerified = source.FeeVerified,
            MemberSnapshot = new WorkflowMemberSnapshotDto
            {
                TotalMembers = source.MemberSnapshot.TotalMembers,
                TotalShareCapital = source.MemberSnapshot.TotalShareCapital
            },
            Documents = source.Documents.Select(doc => new WorkflowDocumentDto
            {
                Id = doc.Id,
                Name = doc.Name,
                Category = doc.Category,
                Status = doc.Status,
                UploadedOn = doc.UploadedOn,
                UploadedBy = doc.UploadedBy,
                DownloadUrl = doc.DownloadUrl
            }).ToList(),
            Timeline = source.Timeline.Select(evt => new WorkflowHistoryEventDto
            {
                Id = evt.Id,
                FromStatus = evt.FromStatus,
                ToStatus = evt.ToStatus,
                ActionBy = evt.ActionBy,
                ActionRole = evt.ActionRole,
                ActionOn = evt.ActionOn,
                Remarks = evt.Remarks
            }).ToList(),
            Checklist = source.Checklist.Select(item => new WorkflowChecklistItemDto
            {
                Id = item.Id,
                Label = item.Label,
                Status = item.Status,
                Remarks = item.Remarks
            }).ToList(),
            Notes = source.Notes.Select(note => new WorkflowNoteDto
            {
                Id = note.Id,
                CreatedBy = note.CreatedBy,
                CreatedOn = note.CreatedOn,
                Visibility = note.Visibility,
                Message = note.Message
            }).ToList()
        };
    }

    private static string GetActorDisplayName(string actorRole)
    {
        return actorRole switch
        {
            WorkflowActorRoles.Applicant => "Applicant",
            WorkflowActorRoles.DealingHand => "Dealing Hand",
            WorkflowActorRoles.AccountOfficer => "Account Officer",
            WorkflowActorRoles.AssistantRegistrar => "Assistant Registrar",
            WorkflowActorRoles.DeputyRegistrar => "Deputy Registrar",
            WorkflowActorRoles.Inspector => "Inspector",
            WorkflowActorRoles.JointRegistrar => "Joint Registrar",
            _ => actorRole
        };
    }

    private static IEnumerable<(WorkflowCaseDetailDto Case, IReadOnlyDictionary<string, WorkflowDocumentDownload> Documents)> BuildSeedCases()
    {
        var caseId = Guid.Parse("6DFBC491-9570-4017-9B1F-B0F3C86FE915");
        var submitted = DateTime.SpecifyKind(DateTime.Parse("2024-07-25T09:15:00Z", CultureInfo.InvariantCulture), DateTimeKind.Utc);
        var detail = new WorkflowCaseDetailDto
        {
            CaseId = caseId,
            Module = "Registration",
            SocietyName = "Sunrise Agro Society",
            ProposedSocietyName = "Sunrise Agro Society (Proposed)",
            TypeOfSociety = "Agriculture",
            AreaOfOperations = "Ludhiana Block A, Vill. Sunet",
            District = "Ludhiana",
            ApplicantName = "Applicant User Singh",
            ApplicantMobile = "9876543210",
            ApplicantEmail = "society@example.com",
            ContactAddress = "Sunet Village, Ludhiana District, Punjab",
            SubmittedOn = submitted,
            CurrentStatus = WorkflowStatusCodes.PendingArReview,
            ForwardedBy = "Deputy Registrar",
            AssignedRole = WorkflowActorRoles.AssistantRegistrar,
            FeeAmount = 2100,
            FeeVerified = false,
            MemberSnapshot = new WorkflowMemberSnapshotDto
            {
                TotalMembers = 21,
                TotalShareCapital = 21000
            },
            Documents = new List<WorkflowDocumentDto>
            {
                new()
                {
                    Id = "doc-addr",
                    Name = "Office_Address.pdf",
                    Category = "Address Proof",
                    Status = "Uploaded",
                    UploadedOn = DateTime.UtcNow,
                    UploadedBy = "Applicant"
                },
                new()
                {
                    Id = "doc-bye",
                    Name = "Draft_Byelaws.pdf",
                    Category = "Bye-laws",
                    Status = "Uploaded",
                    UploadedOn = DateTime.UtcNow,
                    UploadedBy = "Applicant"
                }
            },
            Timeline = new List<WorkflowHistoryEventDto>
            {
                new()
                {
                    Id = "evt-1",
                    FromStatus = null,
                    ToStatus = WorkflowStatusCodes.SubmittedNew,
                    ActionBy = "Applicant",
                    ActionRole = WorkflowActorRoles.Applicant,
                    ActionOn = submitted,
                    Remarks = "New registration submitted"
                },
                new()
                {
                    Id = "evt-2",
                    FromStatus = WorkflowStatusCodes.SubmittedNew,
                    ToStatus = WorkflowStatusCodes.PendingAccountVerify,
                    ActionBy = "Dealing Hand",
                    ActionRole = WorkflowActorRoles.DealingHand,
                    ActionOn = submitted.AddMinutes(30),
                    Remarks = "Forwarded for fee verification"
                },
                new()
                {
                    Id = "evt-3",
                    FromStatus = WorkflowStatusCodes.PendingAccountVerify,
                    ToStatus = WorkflowStatusCodes.PendingDrReview,
                    ActionBy = "Account Officer",
                    ActionRole = WorkflowActorRoles.AccountOfficer,
                    ActionOn = submitted.AddHours(23),
                    Remarks = "Fee verified"
                },
                new()
                {
                    Id = "evt-4",
                    FromStatus = WorkflowStatusCodes.PendingDrReview,
                    ToStatus = WorkflowStatusCodes.PendingArReview,
                    ActionBy = "Deputy Registrar",
                    ActionRole = WorkflowActorRoles.DeputyRegistrar,
                    ActionOn = submitted.AddHours(30),
                    Remarks = "Forwarded to AR jurisdiction"
                }
            },
            Checklist = new List<WorkflowChecklistItemDto>
            {
                new() { Id = "chk-1", Label = "All document copies legible & correct", Status = "pending" },
                new() { Id = "chk-2", Label = "Field verification of office address complete", Status = "pending" },
                new() { Id = "chk-3", Label = "Random member authenticity check (2 members)", Status = "pending" },
                new() { Id = "chk-4", Label = "No conflict with existing societies in area", Status = "pending" }
            },
            Notes = new List<WorkflowNoteDto>()
        };

        var documents = detail.Documents.ToDictionary(
            doc => doc.Id,
            doc => new WorkflowDocumentDownload(doc.Id, doc.Name, "application/pdf", Encoding.UTF8.GetBytes($"Sample document body for {doc.Name}")),
            StringComparer.OrdinalIgnoreCase);

        return new[]
        {
            (detail, (IReadOnlyDictionary<string, WorkflowDocumentDownload>)documents)
        };
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized)
        {
            await TrySyncFromDatabaseAsync(cancellationToken);
            return;
        }

        await _initializationLock.WaitAsync(cancellationToken);
        try
        {
            if (!_initialized)
            {
                await LoadCasesFromDatabaseAsync(cancellationToken);
                _initialized = true;
            }
        }
        finally
        {
            _initializationLock.Release();
        }

        await TrySyncFromDatabaseAsync(cancellationToken);
    }

    private async Task TrySyncFromDatabaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            await LoadCasesFromDatabaseAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to refresh workflow cases from database.");
        }
    }

    private async Task LoadCasesFromDatabaseAsync(CancellationToken cancellationToken)
    {
        var rows = (await _workflowRepository.GetRecentApplicationsAsync(200, cancellationToken)).ToList();

        if (rows.Count == 0 && _cases.IsEmpty)
        {
            foreach (var seed in BuildSeedCases())
            {
                _cases.TryAdd(seed.Case.CaseId, new WorkflowCaseState(seed.Case, seed.Documents));
            }
            return;
        }

        foreach (var row in rows)
        {
            var detail = BuildCaseDetailFromRow(row);
            if (_cases.TryGetValue(row.ApplicationId, out var existing))
            {
                existing.ReplaceDetail(detail);
            }
            else
            {
                _cases[row.ApplicationId] = new WorkflowCaseState(detail, new Dictionary<string, WorkflowDocumentDownload>(StringComparer.OrdinalIgnoreCase));
            }
        }
    }

    private static WorkflowCaseDetailDto BuildCaseDetailFromRow(WorkflowApplicationRow row)
    {
        var (fallbackStatusCode, fallbackRole) = MapStatusFromRegistration(row.StatusId);
        var statusCode = string.IsNullOrWhiteSpace(row.CurrentStatusCode) ? fallbackStatusCode : row.CurrentStatusCode;
        var assignedRole = string.IsNullOrWhiteSpace(row.AssignedRole) ? fallbackRole : row.AssignedRole;
        var contactName = string.IsNullOrWhiteSpace(row.PrimaryContactPersonName) ? "Applicant" : row.PrimaryContactPersonName;

        return new WorkflowCaseDetailDto
        {
            CaseId = row.ApplicationId,
            Module = "Registration",
            SocietyName = row.ProposedSocietyName ?? "Society Application",
            ProposedSocietyName = row.ProposedSocietyName ?? "Society Application",
            TypeOfSociety = "Not Specified",
            AreaOfOperations = row.AreaOfOperations ?? "Not Provided",
            District = "Not Captured",
            ApplicantName = contactName,
            ApplicantMobile = row.ContactMobile,
            ApplicantEmail = row.SocietyEmail,
            ContactAddress = row.ProposedRegisteredAddress,
            SubmittedOn = row.SubmittedOn ?? row.CreatedOn,
            CurrentStatus = statusCode,
            ForwardedBy = contactName,
            AssignedRole = assignedRole,
            FeeAmount = 0,
            FeeVerified = false,
            MemberSnapshot = new WorkflowMemberSnapshotDto { TotalMembers = 0, TotalShareCapital = 0 },
            Documents = new List<WorkflowDocumentDto>(),
            Timeline = new List<WorkflowHistoryEventDto>
            {
                new()
                {
                    Id = $"evt-{Guid.NewGuid():N}",
                    FromStatus = null,
                    ToStatus = statusCode,
                    ActionBy = contactName,
                    ActionRole = assignedRole,
                    ActionOn = row.SubmittedOn ?? row.CreatedOn,
                    Remarks = "Imported from registration module."
                }
            },
            Checklist = new List<WorkflowChecklistItemDto>(),
            Notes = new List<WorkflowNoteDto>()
        };
    }

    private static (string StatusCode, string AssignedRole) MapStatusFromRegistration(int statusId)
    {
        return statusId switch
        {
            ApplicationStatusConstants.Submitted => (WorkflowStatusCodes.SubmittedNew, WorkflowActorRoles.DealingHand),
            ApplicationStatusConstants.Approved => (WorkflowStatusCodes.ApprovedPendingSigning, WorkflowActorRoles.AssistantRegistrar),
            ApplicationStatusConstants.Rejected => (WorkflowStatusCodes.Rejected, WorkflowActorRoles.DeputyRegistrar),
            _ => (WorkflowStatusCodes.SubmittedNew, WorkflowActorRoles.DealingHand)
        };
    }

    private sealed record WorkflowDocumentDownload(string DocumentId, string FileName, string ContentType, byte[] Content);

    private sealed class WorkflowCaseState
    {
        public WorkflowCaseState(WorkflowCaseDetailDto detail, IReadOnlyDictionary<string, WorkflowDocumentDownload> documents)
        {
            Detail = detail;
            Documents = new Dictionary<string, WorkflowDocumentDownload>(documents, StringComparer.OrdinalIgnoreCase);
        }

        public WorkflowCaseDetailDto Detail { get; private set; }
        public Dictionary<string, WorkflowDocumentDownload> Documents { get; }
        public object SyncLock { get; } = new();

        public void ReplaceDetail(WorkflowCaseDetailDto detail)
        {
            Detail = detail;
        }
    }
}
