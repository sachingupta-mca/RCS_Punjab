using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RcsPunjabCoperateSociety.Configurations;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Exceptions;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Models.Workflow;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;
using RcsPunjabCoperateSociety.Repositories.SocietyAmendment;


namespace RcsPunjabCoperateSociety.Services;

public class WorkflowCasesService : IWorkflowCasesService
{
    private readonly ConcurrentDictionary<Guid, WorkflowCaseState> _cases = new();
    private readonly IWorkflowCasesRepository _workflowRepository;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<WorkflowCasesService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly string _forwardFilesRoot;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private readonly ConcurrentDictionary<string, int> _workflowStatusIdCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<(string ActionCode, int FromStatusId), int> _workflowActionIdCache = new();
    private bool _initialized;
    private readonly ISocietyAmendmentRepository _societyAmendmentRepository;
    private readonly Authorization.Common.Authorization.IPermissionApiClient _permissionClient;

    private static readonly HashSet<string> AllowedChecklistStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "pending",
        "verified",
        "query"
    };
    private static readonly HashSet<string> AllowedNoteVisibilities = new(StringComparer.OrdinalIgnoreCase)
    {
        "internal",
        "external"
    };
    private static readonly HashSet<string> ApplicantOnlyStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "RETURNED_APPLICANT",
        "DRAFT"
    };

    public WorkflowCasesService(
    IWorkflowCasesRepository workflowRepository,
    IServiceProvider serviceProvider,
    ILogger<WorkflowCasesService> logger,
    IHttpContextAccessor httpContextAccessor,
    ISocietyAmendmentRepository societyAmendmentRepository,
    Authorization.Common.Authorization.IPermissionApiClient permissionClient,
    IOptions<FileStorageOptions>? fileStorageOptions = null)
{
    _workflowRepository = workflowRepository;
    _serviceProvider = serviceProvider;
    _logger = logger;
    _httpContextAccessor = httpContextAccessor;
    _societyAmendmentRepository = societyAmendmentRepository;
    _permissionClient = permissionClient;

    _forwardFilesRoot = ResolveForwardFilesRoot(fileStorageOptions?.Value);
    Directory.CreateDirectory(_forwardFilesRoot);
}

    public async Task<IReadOnlyCollection<WorkflowCaseSummaryDto>> GetInboxAsync(string? status, string? role, string? module, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        IEnumerable<WorkflowCaseSummaryDto> query = _cases.Values
            .Select(state => ToSummary(state.Detail))
            .Where(item => !ApplicantOnlyStatuses.Contains(item.CurrentStatus));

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

    public async Task<PagedResult<WorkflowCaseSummaryDto>> GetInboxPagedAsync(
        string? status,
        string? role,
        string? module,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        IEnumerable<WorkflowCaseSummaryDto> query = _cases.Values
            .Select(state => ToSummary(state.Detail))
            .Where(item => !ApplicantOnlyStatuses.Contains(item.CurrentStatus));

        var normalizedStatuses = ParseStatusFilter(status);
        if (normalizedStatuses.Count > 0)
        {
            query = query.Where(item => normalizedStatuses.Contains(item.CurrentStatus));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            query = query.Where(item => string.Equals(item.AssignedRole, role, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(module))
        {
            query = query.Where(item => string.Equals(item.Module, module, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var needle = search.Trim();
            query = query.Where(item =>
                item.CaseId.ToString().Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                item.SocietyName.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                item.Module.Contains(needle, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = query.OrderByDescending(item => item.SubmittedOn);
        var totalCount = ordered.Count();
        var safePage = Math.Max(pageNumber, 1);
        var safePageSize = Math.Max(pageSize, 1);
        var items = ordered
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToList();

        return new PagedResult<WorkflowCaseSummaryDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = safePage,
            PageSize = safePageSize
        };
    }

    private static HashSet<string> ParseStatusFilter(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        if (string.Equals(status.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        var parts = status
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return new HashSet<string>(parts, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<WorkflowCaseDetailDto?> GetCaseAsync(Guid caseId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        if (!_cases.TryGetValue(caseId, out var state))
        {
            state = await LoadSingleCaseFromDatabaseAsync(caseId, cancellationToken);
            if (state is null)
            {
                return null;
            }
        }

        await EnsureCaseDocumentsAsync(state, cancellationToken);
        return CloneCase(state.Detail);
    }

    public async Task<IReadOnlyCollection<WorkflowActionConfigDto>> GetActionConfigsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
        {
            return Array.Empty<WorkflowActionConfigDto>();
        }

        var rows = await _workflowRepository.GetWorkflowActionConfigsAsync(userId, cancellationToken);
        var grouped = rows
            .GroupBy(row => new
            {
                row.ActionCode,
                row.ActionName,
                row.ToStatusCode,
                row.RemarksRequired,
                row.RequiresChecklist,
                row.Description
            })
            .Select(group => new WorkflowActionConfigDto
            {
                Key = group.Key.ActionCode,
                Label = group.Key.ActionName,
                Description = group.Key.Description ?? string.Empty,
                ToStatus = group.Key.ToStatusCode,
                FromStatuses = group
                    .Select(item => item.FromStatusCode)
                    .Where(status => !string.IsNullOrWhiteSpace(status))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList(),
                PermissionIds = group
                    .Select(item => item.PermissionId)
                    .Where(permissionId => permissionId != Guid.Empty)
                    .Distinct()
                    .ToList(),
                RemarksRequired = group.Key.RemarksRequired,
                RequiresChecklist = group.Key.RequiresChecklist
            })
            .OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!grouped.Any(item => string.Equals(item.Key, WorkflowActionKeys.ReturnPrevious, StringComparison.OrdinalIgnoreCase)))
        {
            if (WorkflowMasterDefinitions.Actions.TryGetValue(WorkflowActionKeys.ReturnPrevious, out var definition))
            {
                grouped.Add(new WorkflowActionConfigDto
                {
                    Key = definition.Key,
                    Label = definition.Label,
                    Description = "Send file back to the previous officer.",
                    ToStatus = definition.ToStatus,
                    FromStatuses = definition.FromStatuses.ToList(),
                    PermissionIds = new List<Guid>(),
                    RemarksRequired = definition.RemarksRequired,
                    RequiresChecklist = definition.RequiresChecklist
                });
            }
        }

        return grouped;
    }

    public async Task<IReadOnlyCollection<WorkflowNoteDto>> GetNotesAsync(Guid caseId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        if (!_cases.TryGetValue(caseId, out var state))
        {
            throw new WorkflowCaseNotFoundException(caseId);
        }

        var notes = await _workflowRepository.GetWorkflowNotesAsync(new[] { caseId }, cancellationToken);
        var mapped = MapNotes(notes);

        lock (state.SyncLock)
        {
            state.Detail.Notes = mapped.ToList();
        }

        return mapped;
    }

    public async Task<WorkflowNoteDto> AddNoteAsync(
        Guid caseId,
        WorkflowNoteRequestDto request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        if (request is null)
        {
            throw new WorkflowActionValidationException("Note payload is required.");
        }

        if (!_cases.TryGetValue(caseId, out var state))
        {
            throw new WorkflowCaseNotFoundException(caseId);
        }

        var message = request.Message?.Trim();
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new WorkflowActionValidationException("Note message is required.");
        }

        var visibility = string.IsNullOrWhiteSpace(request.Visibility)
            ? "internal"
            : request.Visibility.Trim();

        var normalizedVisibility = visibility.ToLowerInvariant();

        if (!AllowedNoteVisibilities.Contains(normalizedVisibility))
        {
            throw new WorkflowActionValidationException("Note visibility must be 'internal' or 'external'.");
        }

        var noteRecord = new WorkflowNoteRecord
        {
            NoteId = Guid.NewGuid(),
            ApplicationId = caseId,
            Visibility = normalizedVisibility,
            Message = message,
            CreatedByUserId = GetCurrentUserId(),
            CreatedByName = GetCurrentUserDisplayName(),
            CreatedOn = DateTime.UtcNow,
            UpdatedOn = DateTime.UtcNow
        };

        var savedNote = await _workflowRepository.InsertWorkflowNoteAsync(noteRecord, cancellationToken);
        var dto = MapNoteRecord(savedNote);

        lock (state.SyncLock)
        {
            state.Detail.Notes ??= new List<WorkflowNoteDto>();
            state.Detail.Notes.Insert(0, dto);
        }

        return dto;
    }

    public async Task<WorkflowActionResponseDto> PerformActionAsync(
    Guid caseId,
    WorkflowActionRequestDto request,
    CancellationToken cancellationToken)
{
    cancellationToken.ThrowIfCancellationRequested();
    await EnsureInitializedAsync(cancellationToken);

    if (request is null)
        throw new WorkflowActionValidationException("Workflow action payload is required.");

    // 1. Load Case State
    if (!_cases.TryGetValue(caseId, out var state))
    {
        state = await LoadSingleCaseFromDatabaseAsync(caseId, cancellationToken);
        if (state is null)
        {
            throw new WorkflowCaseNotFoundException(caseId);
        }
    }

    // 2. Resolve Current Status
    var pCurrentStatus = state.Detail.CurrentStatus;
    
    // 3. Resolve Action Definition
    if (!WorkflowMasterDefinitions.Actions.TryGetValue(request.Action, out var actionDefinition))
    {
        throw new WorkflowActionValidationException($"Unknown workflow action '{request.Action}'.");
    }

    // 4. Permission Check
    var userId = GetCurrentUserId();
    if (userId == Guid.Empty)
    {
        throw new UnauthorizedAccessException("User authentication required.");
    }

    // Resolve FromStatusId (Generic Lookup)
    int? fromStatusId = null;
    if (!string.IsNullOrWhiteSpace(pCurrentStatus))
    {
        var statusDef = WorkflowMasterDefinitions.Statuses.Values
            .FirstOrDefault(s => string.Equals(s.Status, pCurrentStatus, StringComparison.OrdinalIgnoreCase));
        
        var workflowStatusKey = statusDef?.Status ?? pCurrentStatus;
        
        try 
        {
            try
            {
                _logger.LogInformation("DR_FINAL_APPROVAL action detected! Auto-creating society for application {CaseId}", caseId);
                
                var certificateNumber = $"RCS/{DateTime.UtcNow.Year}/{caseId.ToString().Substring(0, 8).ToUpper()}";
                var actorUserId = GetCurrentUserId();
                
                _logger.LogInformation("Certificate number: {CertificateNumber}, Actor user: {ActorUserId}", certificateNumber, actorUserId);
                
                // Use service scope to resolve scoped repository
                using var scope = _serviceProvider.CreateScope();
                var appRegRepository = scope.ServiceProvider.GetRequiredService<IApplicationRegistrationRepository>();
                
                await appRegRepository.CreateSocietyFromApplicationAsync(
                    caseId,
                    DateTime.UtcNow,
                    certificateNumber,
                    null,  // Certificate path can be updated later
                    DateTime.UtcNow,
                    actorUserId,
                    cancellationToken);
                
                _logger.LogInformation("Successfully auto-created society for application {CaseId}", caseId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to auto-create society for application {CaseId}. Error: {ErrorMessage}", caseId, ex.Message);
                // Don't fail the workflow action if society creation fails
            }

            if (statusDef != null || WorkflowMasterDefinitions.Statuses.ContainsKey(pCurrentStatus))
            {
                fromStatusId = await GetWorkflowStatusIdAsync(workflowStatusKey, cancellationToken);
            }
        }
        
        catch (InvalidOperationException) 
        {
            // Status not in DB (e.g. DRAFT), treat as null for ID lookup
            fromStatusId = null;
        }
    }

    // Database lookup for Action Config + Permission
    var actionFromDb = await GetWorkflowActionWithPermissionAsync(request.Action, fromStatusId, cancellationToken);
    
    if (string.IsNullOrEmpty(actionFromDb.PermissionKey))
    {
         throw new InvalidOperationException($"Security Configuration Error: Action '{request.Action}' has no assigned permission.");
    }

    var hasPermission = await _permissionClient.HasPermissionAsync(userId, actionFromDb.PermissionKey);
    if (!hasPermission)
    {
        throw new UnauthorizedAccessException($"User does not have permission to execute action: {request.Action}");
    }

    _logger.LogInformation(
        "Permission check passed for user {UserId}, action {Action}, permission {Permission}",
        userId, request.Action, actionFromDb.PermissionKey);


    // 5. Build Transition Plan
    var transitionPlan = BuildTransitionPlan(state, request, actionDefinition);
    
    // 6. Resolve Target Business Status for Repository
    string? targetBusinessStatus = null;
    if (!string.IsNullOrWhiteSpace(transitionPlan.ToStatus))
    {
         var toStatusDef = WorkflowMasterDefinitions.GetStatus(transitionPlan.ToStatus);
        //  targetBusinessStatus = toStatusDef?.Status ?? transitionPlan.ToStatus;
    }
     else
    {
        // Registration workflow: use existing logic or definition
        if (!string.IsNullOrWhiteSpace(transitionPlan.ToStatus))
        {
             var toStatusDef = WorkflowMasterDefinitions.GetStatus(transitionPlan.ToStatus);
             targetBusinessStatus = toStatusDef?.Status ?? transitionPlan.ToStatus;
        }
    }

    // 7. Persist (Generic)
    await _workflowRepository.PersistWorkflowTransitionAsync(
        caseId, 
        transitionPlan, 
        fromStatusId ?? 0, // Should be resolved if persisting history
        await GetWorkflowStatusIdAsync(transitionPlan.ToStatus, cancellationToken),
        actionFromDb.ActionId,
        userId,
        targetBusinessStatus,
        cancellationToken);

    _logger.LogInformation(
        "Workflow action '{Action}' executed for case {CaseId}",
        request.Action, caseId);

    // 8. Apply In-Memory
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
            
            // Fallback: Check if this case contains the document metadata but not the content
            var docDto = state.Detail.Documents.FirstOrDefault(d => string.Equals(d.Id, documentId, StringComparison.OrdinalIgnoreCase));
            if (docDto != null)
            {
                 // Found the document metadata! Now fetch the actual file content from disk.
                 using var scope = _serviceProvider.CreateScope();
                 
                 // Handle based on Module type
                 if (string.Equals(state.Detail.Module, "AMENDMENT", StringComparison.OrdinalIgnoreCase))
                 {
                      var amendRepo = scope.ServiceProvider.GetRequiredService<ISocietyAmendmentDocumentRepository>();
                      if (Guid.TryParse(state.Detail.CaseId.ToString(), out var amendmentId))
                      {
                           // For amendments, the ID we use in DTO is currently DocumentType (string)
                           // Check EnsureCaseDocumentsAsync logic for Amendment
                           var amendDoc = await amendRepo.GetByTypeAsync(amendmentId, docDto.Id);
                           if (amendDoc != null && File.Exists(amendDoc.FilePath))
                           {
                                var bytes = await File.ReadAllBytesAsync(amendDoc.FilePath, cancellationToken);
                                return (amendDoc.OriginalFileName, bytes, amendDoc.MimeType ?? "application/pdf");
                           }
                      }
                 }
                 else 
                 {
                      // Registration / Default
                      var appRepo = scope.ServiceProvider.GetRequiredService<IApplicationRegistrationRepository>();
                      if (Guid.TryParse(documentId, out var docGuid) && Guid.TryParse(state.Detail.CaseId.ToString(), out var appGuid))
                      {
                           var dbDoc = await appRepo.GetDocumentAsync(appGuid, docGuid, cancellationToken);
                           if (dbDoc != null && File.Exists(dbDoc.StoragePath))
                           {
                                var bytes = await File.ReadAllBytesAsync(dbDoc.StoragePath, cancellationToken);
                                // Simple MIME type detection or default
                                var contentType = "application/octet-stream";
                                if (dbDoc.OriginalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) contentType = "application/pdf";
                                else if (dbDoc.OriginalFileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)) contentType = "image/jpeg";
                                else if (dbDoc.OriginalFileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) contentType = "image/png";
                                
                                return (dbDoc.OriginalFileName, bytes, contentType);
                           }
                      }
                 }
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

    public async Task<WorkflowForwardFileResponseDto> ForwardFileAsync(
        Guid caseId,
        WorkflowForwardFileRequestDto request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        if (request is null)
        {
            throw new WorkflowActionValidationException("Forward file payload is required.");
        }

        if (!_cases.ContainsKey(caseId))
        {
            throw new WorkflowCaseNotFoundException(caseId);
        }

        var forwardTo = request.ForwardTo?.Trim();
        if (string.IsNullOrWhiteSpace(forwardTo))
        {
            throw new WorkflowActionValidationException("Forward to officer is required.");
        }

        var fileName = request.FileName?.Trim();
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new WorkflowActionValidationException("Attached document file name is required.");
        }

        if (string.IsNullOrWhiteSpace(request.FileContentBase64))
        {
            throw new WorkflowActionValidationException("Attached document content is required.");
        }

        byte[] fileContent;
        try
        {
            fileContent = Convert.FromBase64String(request.FileContentBase64);
        }
        catch (FormatException ex)
        {
            throw new WorkflowActionValidationException("Attached document content is not valid base64.", ex);
        }

        if (fileContent.Length == 0)
        {
            throw new WorkflowActionValidationException("Attached document cannot be empty.");
        }

        string relativePath;
        try
        {
            relativePath = await SaveForwardedFileToDisk(caseId, fileName, fileContent, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to store forwarded file for case {CaseId}", caseId);
            throw new WorkflowActionValidationException("Unable to store the attached document. Please try again.");
        }

        var record = new WorkflowForwardedFileRecord
        {
            ForwardId = Guid.NewGuid(),
            ApplicationId = caseId,
            ForwardTo = forwardTo,
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim(),
            OriginalFileName = fileName,
            MimeType = string.IsNullOrWhiteSpace(request.MimeType)
                ? "application/octet-stream"
                : request.MimeType.Trim(),
            StoragePath = relativePath,
            FileSizeBytes = fileContent.LongLength,
            CreatedOn = DateTime.UtcNow,
            CreatedBy = GetCurrentUserId()
        };

        var savedRecord = await _workflowRepository.SaveForwardedFileAsync(record, cancellationToken);

        return new WorkflowForwardFileResponseDto
        {
            ReferenceId = savedRecord.ForwardId.ToString("N"),
            CaseId = savedRecord.ApplicationId,
            ForwardTo = savedRecord.ForwardTo,
            Remarks = savedRecord.Remarks,
            StoredFileName = Path.GetFileName(savedRecord.StoragePath),
            StoragePath = savedRecord.StoragePath,
            UploadedOn = savedRecord.CreatedOn
        };
    }


    public async Task<WorkflowFieldReportResponseDto> UploadFieldReportAsync(
        Guid caseId,
        WorkflowFieldReportRequestDto request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureInitializedAsync(cancellationToken);

        if (request is null)
        {
            throw new WorkflowActionValidationException("Field report payload is required.");
        }

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("User authentication required.");
        }

        if (!_cases.TryGetValue(caseId, out var state))
        {
            state = await LoadSingleCaseFromDatabaseAsync(caseId, cancellationToken);
            if (state is null)
            {
                throw new WorkflowCaseNotFoundException(caseId);
            }
        }

        var currentStatus = state.Detail.CurrentStatus;
        if (!string.Equals(currentStatus, WorkflowStatusCodes.PendingInspectorVerify, StringComparison.OrdinalIgnoreCase))
        {
             throw new WorkflowActionValidationException("Field reports can only be uploaded when case is pending inspector verification.");
        }

        byte[] fileContent;
        try
        {
            fileContent = Convert.FromBase64String(request.FileContentBase64);
        }
        catch (FormatException ex)
        {
            throw new WorkflowActionValidationException("Document content is not valid base64.", ex);
        }

        var inspectorId = userId.ToString();
        var safeFileName = SanitizeFileName(request.FileName);
        
        // Determine root path for field reports
        var fieldReportsRoot = Path.Combine(AppContext.BaseDirectory, "uploads", "field-reports");
        
        // Relative path: {ApplicationId}/{InspectorId}/{FileName}
        var relativePath = Path.Combine(caseId.ToString(), inspectorId, safeFileName);
        var absolutePath = Path.Combine(fieldReportsRoot, relativePath);
        
        var directory = Path.GetDirectoryName(absolutePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
        
        await File.WriteAllBytesAsync(absolutePath, fileContent, cancellationToken);

        using var scope = _serviceProvider.CreateScope();
        var appRepo = scope.ServiceProvider.GetRequiredService<IApplicationRegistrationRepository>();
        
        int docTypeId;
        try 
        {
            docTypeId = await appRepo.GetDocumentTypeIdAsync("FIELD_REPORT", cancellationToken);
        } 
        catch 
        {
             // Fallback try 'Field Report' if enum name differs
             docTypeId = await appRepo.GetDocumentTypeIdAsync("Field Report", cancellationToken);
        }

        var docDetail = new DocumentUploadDetail
        {
            DocumentId = Guid.NewGuid(),
            ApplicationId = caseId,
            DocumentTypeId = docTypeId,
            OriginalFileName = request.FileName,
            StoragePath = relativePath, 
            FileSizeBytes = fileContent.Length,
            UploadedBy = userId,
            UploadedOn = DateTime.UtcNow
        };
        
        await appRepo.UpsertDocumentAsync(docDetail, cancellationToken);
        
        lock (state.SyncLock)
        {
             state.Detail.Documents.Add(new WorkflowDocumentDto
             {
                 Id = docDetail.DocumentId.ToString(),
                 Name = docDetail.OriginalFileName,
                 Category = "Field Report",
                 Status = "Uploaded",
                 UploadedOn = docDetail.UploadedOn,
                 UploadedBy = GetCurrentUserDisplayName(),
                 DownloadUrl = $"/api/Workflow/documents/{docDetail.DocumentId}/download"
             });
        }

        return new WorkflowFieldReportResponseDto {
            DocumentId = docDetail.DocumentId,
            FileName = docDetail.OriginalFileName,
            DownloadUrl = $"/api/Workflow/documents/{docDetail.DocumentId}/download",
            UploadedOn = docDetail.UploadedOn
        };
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
            if (string.Equals(actionDefinition.Key, WorkflowActionKeys.ReturnPrevious, StringComparison.OrdinalIgnoreCase))
            {
                targetStatus = ResolvePreviousStatus(state, currentStatus);
            }
            var assignedRole = WorkflowMasterDefinitions.GetStatus(targetStatus).AssignedRole;
            var actorDisplayName = GetActorDisplayName(actorRole);
            var statusMessage = string.IsNullOrWhiteSpace(actionDefinition.StatusMessage)
                ? $"Status updated to {targetStatus}."
                : actionDefinition.StatusMessage;

            //  var currentStatus = state.Detail.CurrentStatus; 
            // if (!actionDefinition.FromStatuses.Contains(currentStatus, StringComparer.OrdinalIgnoreCase))
            // {
            //     throw new WorkflowActionValidationException($"Action '{request.Action}' is not allowed from status '{currentStatus}'.");
            // }
            // if (actionDefinition.RequiresChecklist &&
            //     state.Detail.Checklist.Any(item => !string.Equals(item.Status, "verified", StringComparison.OrdinalIgnoreCase)))
            // {
            //     throw new WorkflowActionValidationException("All checklist items must be verified before performing this action.");
            // }
            // string actorRole;
            // try
            // {
            //     actorRole = actionDefinition.GetActorRoleForStatus(currentStatus);
            // }
            // catch (InvalidOperationException ex)
            // {
            //     throw new WorkflowActionValidationException(ex.Message);
            // }
            // var targetStatus = actionDefinition.ToStatus;
            // if (string.Equals(actionDefinition.Key, WorkflowActionKeys.ReturnPrevious, StringComparison.OrdinalIgnoreCase))
            // {
            //     targetStatus = ResolvePreviousStatus(state, currentStatus);
            // }
            // var assignedRole = WorkflowMasterDefinitions.GetStatus(targetStatus).AssignedRole;
            // var actorDisplayName = GetActorDisplayName(actorRole);
            // var statusMessage = string.IsNullOrWhiteSpace(actionDefinition.StatusMessage)
            //     ? $"Status updated to {targetStatus}."
            //     : actionDefinition.StatusMessage;
            // [NEW] Calculate Business Logic Here
            bool isAmendment = targetStatus.StartsWith("AMEND_", StringComparison.OrdinalIgnoreCase);
            bool isLocked = true;
            int registrationStatusId = 0;
            if (isAmendment)
            {
                // Logic: Returned to society = unlocked, else locked
                isLocked = !targetStatus.Equals("AMEND_RETURNED_SOCIETY", StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                registrationStatusId = MapRegistrationStatusId(targetStatus);
            }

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
                string.Equals(request.Action, WorkflowActionKeys.Resubmit, StringComparison.OrdinalIgnoreCase), 
                isAmendment,          // [NEW]
                isLocked,             // [NEW]
                registrationStatusId,  // [NEW]
                request.Module        // [NEW]
                );
        }
    }

    private static string ResolvePreviousStatus(WorkflowCaseState state, string currentStatus)
    {
        var lastEvent = state.Detail.Timeline
            .OrderByDescending(evt => evt.ActionOn)
            .FirstOrDefault(evt =>
                string.Equals(evt.ToStatus, currentStatus, StringComparison.OrdinalIgnoreCase));

        if (lastEvent?.FromStatus is null)
        {
            throw new WorkflowActionValidationException(
                "Previous officer could not be determined for this case.");
        }

        return lastEvent.FromStatus;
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

    private static string ResolveForwardFilesRoot(FileStorageOptions? options)
    {
        var configured = options?.WorkflowFilesRoot;
        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = Path.Combine("uploads", "workflow-forwarded");
        }

        return Path.IsPathRooted(configured)
            ? configured
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configured));
    }

    private async Task<string> SaveForwardedFileToDisk(
        Guid caseId,
        string originalFileName,
        byte[] content,
        CancellationToken cancellationToken)
    {
        var storedFileName = $"{DateTime.UtcNow:yyyyMMddHHmmssfff}_{SanitizeFileName(originalFileName)}";
        var relativePath = NormalizeForwardRelativePath(Path.Combine(caseId.ToString(), storedFileName));
        var absolutePath = GetForwardAbsolutePath(relativePath);
        var directory = Path.GetDirectoryName(absolutePath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException("Unable to determine storage directory for forwarded file.");
        }

        Directory.CreateDirectory(directory);

        await using var stream = new FileStream(
            absolutePath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);
        await stream.WriteAsync(content, cancellationToken);

        return relativePath;
    }

    private string GetForwardAbsolutePath(string relativePath)
    {
        var normalized = NormalizeForwardRelativePath(relativePath).Replace('/', Path.DirectorySeparatorChar);
        return Path.Combine(_forwardFilesRoot, normalized);
    }

    private static string NormalizeForwardRelativePath(string relativePath)
    {
        return relativePath.Replace('\\', '/').TrimStart('/');
    }

    private static string SanitizeFileName(string fileName)
    {
        var sanitized = Path.GetFileName(string.IsNullOrWhiteSpace(fileName) ? $"document_{DateTime.UtcNow.Ticks}" : fileName);
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            sanitized = sanitized.Replace(invalid, '_');
        }
        return sanitized;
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

    private async Task<WorkflowActionWithPermission> GetWorkflowActionWithPermissionAsync(
        string actionCode,
        int? fromStatusId,
        CancellationToken cancellationToken)
    {
        // Use the SocietyAmendmentRepository's GetWorkflowActionAsync method
        // which already has the proper database connection logic
        var action = await _societyAmendmentRepository.GetWorkflowActionAsync(
            actionCode,
            fromStatusId,
            null); // No transaction needed for read-only query

        return new WorkflowActionWithPermission
        {
            ActionId = action.ActionId,
            FromStatusId = action.FromStatusId,
            ToStatusId = action.ToStatusId,
            RemarksRequired = action.RemarksRequired,
            PermissionKey = action.PermissionKey
        };
    }

    private record WorkflowActionWithPermission
    {
        public int ActionId { get; init; }
        public int? FromStatusId { get; init; }
        public int ToStatusId { get; init; }
        public bool RemarksRequired { get; init; }
        public string? PermissionKey { get; init; }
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

    private string GetCurrentUserDisplayName()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var displayName = user?.Identity?.Name ?? user?.FindFirst(ClaimTypes.Name)?.Value;
        return string.IsNullOrWhiteSpace(displayName) ? "Workflow User" : displayName;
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

        var historyLookup = new Dictionary<Guid, IReadOnlyList<WorkflowHistoryRow>>();
        var noteLookup = new Dictionary<Guid, IReadOnlyList<WorkflowNoteRecord>>();

        if (rows.Count > 0)
        {
            var history = await _workflowRepository.GetWorkflowHistoryAsync(
                rows.Select(row => row.ApplicationId),
                cancellationToken);

            historyLookup = history
                .GroupBy(evt => evt.ApplicationId)
                .ToDictionary(
                    grp => grp.Key,
                    grp => (IReadOnlyList<WorkflowHistoryRow>)grp.OrderBy(evt => evt.ActionOn).ToList());

            var notes = await _workflowRepository.GetWorkflowNotesAsync(
                rows.Select(row => row.ApplicationId),
                cancellationToken);

            noteLookup = notes
                .GroupBy(note => note.ApplicationId)
                .ToDictionary(
                    grp => grp.Key,
                    grp => (IReadOnlyList<WorkflowNoteRecord>)grp.ToList());
        }

        foreach (var row in rows)
        {
            historyLookup.TryGetValue(row.ApplicationId, out var timeline);
            noteLookup.TryGetValue(row.ApplicationId, out var noteRows);
            var detail = BuildCaseDetailFromRow(row, timeline, noteRows);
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

    private async Task EnsureCaseDocumentsAsync(WorkflowCaseState state, CancellationToken cancellationToken)
    {
        if (state.Detail.Documents.Count > 0)
        {
            return;
        }

        List<WorkflowDocumentDto> documents = new();

        if (string.Equals(state.Detail.Module, "Amendment", StringComparison.OrdinalIgnoreCase))
        {
            using var scope = _serviceProvider.CreateScope();
            var docRepo = scope.ServiceProvider.GetRequiredService<ISocietyAmendmentDocumentRepository>();
            var amendmentDocs = await docRepo.GetByAmendmentIdAsync(state.Detail.CaseId);
            
            if (amendmentDocs != null)
            {
                documents = amendmentDocs.Select(doc => new WorkflowDocumentDto
                {
                    Id = doc.DocumentType, // Using type as ID since it's unique per amendment
                    Name = doc.OriginalFileName,
                    Category = doc.DocumentType,
                    Status = "Uploaded",
                    UploadedOn = doc.UploadedAt,
                    UploadedBy = "Society", // or doc.UploadedBy which is a Guid
                    DownloadUrl = $"/api/society-amendments/{state.Detail.CaseId}/documents/download?type={Uri.EscapeDataString(doc.DocumentType)}"
                }).ToList();
            }
        }
        else if (string.Equals(state.Detail.Module, "Audit Calendar", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        else
        {
            using var scope = _serviceProvider.CreateScope();
            var registrationRepository = scope.ServiceProvider.GetRequiredService<IApplicationRegistrationRepository>();
            var application = await registrationRepository.GetAsync(state.Detail.CaseId, cancellationToken);
            if (application?.Documents is null || application.Documents.Count == 0)
            {
                return;
            }

            documents = application.Documents.Select(doc => new WorkflowDocumentDto
            {
                Id = doc.DocumentId.ToString(),
                Name = doc.OriginalFileName,
                Category = string.IsNullOrWhiteSpace(doc.DocumentTypeName) ? "Supporting Document" : doc.DocumentTypeName,
                Status = "Uploaded",
                UploadedOn = doc.UploadedOn,
                UploadedBy = "Applicant",
                DownloadUrl = BuildRegistrationDownloadPath(state.Detail.CaseId, doc.DocumentId)
            }).ToList();
        }

        lock (state.SyncLock)
        {
            if (state.Detail.Documents.Count == 0)
            {
                state.Detail.Documents = documents;
            }
        }
    }

    private async Task<WorkflowCaseState?> LoadSingleCaseFromDatabaseAsync(
        Guid caseId,
        CancellationToken cancellationToken)
    {
        var row = await _workflowRepository.GetApplicationByIdAsync(caseId, cancellationToken);
        if (row is null)
        {
            return null;
        }

        IReadOnlyList<WorkflowHistoryRow>? timeline = null;
        var history = await _workflowRepository.GetWorkflowHistoryAsync(
            new[] { caseId },
            cancellationToken);
        if (history?.Count > 0)
        {
            timeline = history
                .OrderBy(evt => evt.ActionOn)
                .ToList();
        }

        IReadOnlyList<WorkflowNoteRecord>? noteRows = null;
        var notes = await _workflowRepository.GetWorkflowNotesAsync(new[] { caseId }, cancellationToken);
        if (notes?.Count > 0)
        {
            noteRows = notes.ToList();
        }

        var detail = BuildCaseDetailFromRow(row, timeline, noteRows);
        var state = new WorkflowCaseState(
            detail,
            new Dictionary<string, WorkflowDocumentDownload>(StringComparer.OrdinalIgnoreCase));
        _cases[caseId] = state;
        return state;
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

    private static WorkflowCaseDetailDto BuildCaseDetailFromRow(
        WorkflowApplicationRow row,
        IReadOnlyList<WorkflowHistoryRow>? historyRows,
        IReadOnlyList<WorkflowNoteRecord>? noteRows)
    {
        string statusCode;
        string assignedRole;

        if (string.Equals(row.Module, "Amendment", StringComparison.OrdinalIgnoreCase))
        {
            // Map business status to workflow status for Amendment
            statusCode = row.CurrentStatusCode switch
            {
                "SUBMITTED" => "AMEND_AR_PENDING",
                "RETURNED" => "AMEND_RETURNED_SOCIETY",
                "APPROVED" => "AMEND_APPROVED",
                "REJECTED" => "AMEND_REJECTED",
                _ => row.CurrentStatusCode ?? "DRAFT"
            };

            // Get assigned role from master definition or row
            var statusDef = WorkflowMasterDefinitions.GetStatus(statusCode);
            assignedRole = statusDef?.AssignedRole ?? row.AssignedRole ?? "Unknown";
        }
        else
        {
            // Registration Logic
            var (fallbackStatusCode, fallbackRole) = MapStatusFromRegistration(row.StatusId);
            statusCode = string.IsNullOrWhiteSpace(row.CurrentStatusCode) ? fallbackStatusCode : row.CurrentStatusCode;
            assignedRole = ResolveActorRole(string.IsNullOrWhiteSpace(row.AssignedRole) ? fallbackRole : row.AssignedRole);
        }

        var contactName = string.IsNullOrWhiteSpace(row.PrimaryContactPersonName) ? "Applicant" : row.PrimaryContactPersonName;
        var timeline = BuildTimelineEvents(row, historyRows, statusCode, assignedRole, contactName);

        return new WorkflowCaseDetailDto
        {
            CaseId = row.ApplicationId,
            Module = row.Module, // Use dynamic module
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
            FeeAmount = row.FeeAmount ?? 0,
            FeeVerified = !IsStatusBeforeFeeVerification(statusCode),
            MemberSnapshot = new WorkflowMemberSnapshotDto 
            { 
                TotalMembers = row.TotalMembers ?? 0, 
                TotalShareCapital = row.TotalShareCapital ?? 0 
            },
            Documents = new List<WorkflowDocumentDto>(),
            Timeline = timeline,
            Checklist = new List<WorkflowChecklistItemDto>(),
            Notes = MapNotes(noteRows)
        };
    }

    private static string BuildRegistrationDownloadPath(Guid applicationId, Guid documentId)
    {
        // TODO: Handle Amendment downloads or make this generic
        return $"/registrations/{applicationId}/documents/{documentId}/download";
    }

    private static List<WorkflowNoteDto> MapNotes(IEnumerable<WorkflowNoteRecord>? noteRows)
    {
        if (noteRows is null)
        {
            return new List<WorkflowNoteDto>();
        }

        return noteRows
            .OrderByDescending(note => note.CreatedOn)
            .Select(MapNoteRecord)
            .ToList();
    }

    private static WorkflowNoteDto MapNoteRecord(WorkflowNoteRecord note)
    {
        return new WorkflowNoteDto
        {
            Id = note.NoteId.ToString("N"),
            CreatedBy = string.IsNullOrWhiteSpace(note.CreatedByName) ? "Workflow User" : note.CreatedByName,
            CreatedOn = note.CreatedOn,
            Visibility = string.IsNullOrWhiteSpace(note.Visibility) ? "internal" : note.Visibility,
            Message = note.Message ?? string.Empty
        };
    }

    private static bool IsStatusBeforeFeeVerification(string statusCode)
    {
        return string.Equals(statusCode, WorkflowStatusCodes.Draft, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(statusCode, WorkflowStatusCodes.SubmittedNew, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(statusCode, WorkflowStatusCodes.SubmittedResubmit, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(statusCode, WorkflowStatusCodes.ReturnedApplicant, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(statusCode, WorkflowStatusCodes.PendingAccountVerify, StringComparison.OrdinalIgnoreCase);
    }

    private static List<WorkflowHistoryEventDto> BuildTimelineEvents(
        WorkflowApplicationRow row,
        IReadOnlyList<WorkflowHistoryRow>? historyRows,
        string currentStatus,
        string assignedRole,
        string contactName)
    {
        var submittedOn = row.SubmittedOn ?? row.CreatedOn;
        var initialStatus = historyRows?.FirstOrDefault()?.FromStatusCode;
        if (string.IsNullOrWhiteSpace(initialStatus))
        {
            initialStatus = WorkflowStatusCodes.SubmittedNew;
        }

        var events = new List<WorkflowHistoryEventDto>
        {
            new()
            {
                Id = $"evt-{row.ApplicationId:N}-submitted",
                FromStatus = null,
                ToStatus = initialStatus,
                ActionBy = contactName,
                ActionRole = WorkflowActorRoles.Applicant,
                ActionOn = submittedOn,
                Remarks = "Application submitted."
            }
        };

        if (historyRows is not null && historyRows.Count > 0)
        {
            foreach (var history in historyRows)
            {
                // Resolve role from definitions since DB doesn't store it
                var actorRole = WorkflowActorRoles.DealingHand; // Default
                if (!string.IsNullOrEmpty(history.FromStatusCode) && 
                    WorkflowMasterDefinitions.TryGetStatus(history.FromStatusCode, out var fromStatusDef))
                {
                    actorRole = fromStatusDef.AssignedRole;
                }
                else if (string.IsNullOrEmpty(history.FromStatusCode))
                {
                   // Likely submission
                   actorRole = WorkflowActorRoles.Applicant;
                }
                
                // Override for specific cases if needed
                if (history.ActorRoleKey != null) 
                {
                     actorRole = ResolveActorRole(history.ActorRoleKey, history.TargetRoleKey);
                }

                events.Add(new WorkflowHistoryEventDto
                {
                    Id = history.HistoryId.ToString("N"),
                    FromStatus = history.FromStatusCode,
                    ToStatus = history.ToStatusCode ?? currentStatus,
                    ActionBy = GetActorDisplayName(actorRole),
                    ActionRole = actorRole,
                    ActionOn = history.ActionOn,
                    Remarks = history.Remarks
                });
            }
        }
        else if (!string.Equals(currentStatus, initialStatus, StringComparison.OrdinalIgnoreCase))
        {
            events.Add(new WorkflowHistoryEventDto
            {
                Id = $"evt-{row.ApplicationId:N}-current",
                FromStatus = initialStatus,
                ToStatus = currentStatus,
                ActionBy = GetActorDisplayName(assignedRole),
                ActionRole = assignedRole,
                ActionOn = submittedOn,
                Remarks = "Imported from registration module."
            });
        }

        return events
            .OrderBy(evt => evt.ActionOn)
            .ToList();
    }

    private static string ResolveActorRole(params string?[] roleKeys)
    {
        foreach (var roleKey in roleKeys)
        {
            var resolved = ResolveActorRoleInternal(roleKey);
            if (!string.IsNullOrEmpty(resolved))
            {
                return resolved;
            }
        }

        return WorkflowActorRoles.DealingHand;
    }

    private static string ResolveActorRoleInternal(string? roleKey)
    {
        var normalized = NormalizeRoleKey(roleKey);
        if (string.IsNullOrEmpty(normalized))
        {
            return string.Empty;
        }

        return normalized switch
        {
            "APPLICANT" => WorkflowActorRoles.Applicant,
            "DEALINGHAND" => WorkflowActorRoles.DealingHand,
            "ACCOUNTOFFICER" => WorkflowActorRoles.AccountOfficer,
            "DEPUTYREGISTRAR" => WorkflowActorRoles.DeputyRegistrar,
            "ASSISTANTREGISTRAR" => WorkflowActorRoles.AssistantRegistrar,
            "INSPECTOR" => WorkflowActorRoles.Inspector,
            "JOINTREGISTRAR" => WorkflowActorRoles.JointRegistrar,
            _ => normalized
        };
    }

    private static string NormalizeRoleKey(string? roleKey)
    {
        if (string.IsNullOrWhiteSpace(roleKey))
        {
            return string.Empty;
        }

        return roleKey
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .ToUpperInvariant();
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

  private async Task<WorkflowCaseState> LoadAmendmentCaseAsync(
    Guid amendmentId,
    CancellationToken cancellationToken)
{
    var amendment = await _societyAmendmentRepository
        .GetByIdAsync(amendmentId);

    if (amendment == null)
        throw new WorkflowCaseNotFoundException(amendmentId);

    // Workflow must NOT start from draft
    if (string.Equals(amendment.Status, "DRAFT", StringComparison.OrdinalIgnoreCase))
        throw new WorkflowActionValidationException(
            "Workflow actions are not allowed while amendment is in draft state.");

    //  Business → Workflow status mapping
    var workflowStatus = amendment.Status switch
    {
        "SUBMITTED" => "AMEND_AR_PENDING",
        "RETURNED"  => "AMEND_RETURNED_SOCIETY",
        "APPROVED"  => "AMEND_APPROVED",
        "REJECTED"  => "AMEND_REJECTED",
        _ => throw new WorkflowActionValidationException(
                $"Unsupported amendment status '{amendment.Status}'.")
    };

    var statusDef = WorkflowMasterDefinitions.GetStatus(workflowStatus);

    var detail = new WorkflowCaseDetailDto
    {
        CaseId = amendment.AmendmentId,
        Module = "AMENDMENT",
        CurrentStatus = workflowStatus,
        AssignedRole = statusDef.AssignedRole,
        // Fallback to updated_at or created_at for legacy amendments
        SubmittedOn = amendment.SubmittedAt 
            ?? amendment.UpdatedAt 
            ?? amendment.CreatedAt,
        Timeline = new List<WorkflowHistoryEventDto>(),
        Documents = new List<WorkflowDocumentDto>(),
        Checklist = new List<WorkflowChecklistItemDto>(),
        Notes = new List<WorkflowNoteDto>()
    };

    return new WorkflowCaseState(
        detail,
        new Dictionary<string, WorkflowDocumentDownload>(StringComparer.OrdinalIgnoreCase)
    );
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

     private static int MapRegistrationStatusId(string statusCode)
    {
        if (string.Equals(statusCode, WorkflowStatusCodes.ReturnedApplicant, StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatusConstants.Draft;
        }

        if (string.Equals(statusCode, WorkflowStatusCodes.ApprovedPendingSigning, StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatusConstants.Approved;
        }

        if (string.Equals(statusCode, WorkflowStatusCodes.Rejected, StringComparison.OrdinalIgnoreCase))
        {
            return ApplicationStatusConstants.Rejected;
        }

        // Default all other workflow states to Submitted (covers SUBMITTED_* and PENDING_* states)
        return ApplicationStatusConstants.Submitted;
    }

    private static string MapAmendmentBusinessStatus(string workflowStatus)
    {
        // Map workflow status codes to business status
        return workflowStatus switch
        {
            "AMEND_AR_PENDING" => "SUBMITTED",
            "AMEND_RETURNED_SOCIETY" => "RETURNED",
            "AMEND_JRAR_PENDING" => "SUBMITTED",
            "AMEND_REGISTRAR_PENDING" => "SUBMITTED",
            "AMEND_APPROVED" => "APPROVED",
            "AMEND_REJECTED" => "REJECTED",
            _ => "SUBMITTED" // Default to SUBMITTED for any unknown status
        };
    }
}
