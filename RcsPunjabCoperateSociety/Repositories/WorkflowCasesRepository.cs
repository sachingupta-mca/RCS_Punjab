using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using Dapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Models.Workflow;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Repositories.SocietyAmendment;

namespace RcsPunjabCoperateSociety.Repositories;

public class WorkflowCasesRepository : IWorkflowCasesRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<WorkflowCasesRepository> _logger;
    private readonly IAuditCalendarRepository _auditCalendarRepository;
    private readonly ISocietyAmendmentRepository _societyAmendmentRepository;
    private readonly IApplicationRegistrationRepository _applicationRegistrationRepository;

    public WorkflowCasesRepository(IDbConnectionFactory connectionFactory, ILogger<WorkflowCasesRepository> logger, IAuditCalendarRepository auditCalendarRepository, ISocietyAmendmentRepository societyAmendmentRepository, IApplicationRegistrationRepository applicationRegistrationRepository)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
        _auditCalendarRepository = auditCalendarRepository;
        _societyAmendmentRepository = societyAmendmentRepository;
        _applicationRegistrationRepository = applicationRegistrationRepository;
    }

    public async Task<IReadOnlyCollection<WorkflowApplicationRow>> GetRecentApplicationsAsync(int limit, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
SELECT ar.application_id          AS ApplicationId,
       ar.application_number       AS ApplicationNumber,
       ar.status_id                AS StatusId,
       ar.current_status_code      AS CurrentStatusCode,
       ar.assigned_role            AS AssignedRole,
       ar.created_on               AS CreatedOn,
       ar.submitted_on             AS SubmittedOn,
       COALESCE(scd.proposed_society_name, 'Society Application') AS ProposedSocietyName,
       scd.area_of_operations      AS AreaOfOperations,
       scd.primary_contact_person_name AS PrimaryContactPersonName,
         scd.contact_mobile        AS ContactMobile,
         scd.society_email         AS SocietyEmail,
         scd.proposed_registered_address AS ProposedRegisteredAddress,
         fd.calculated_registration_fee AS FeeAmount,
         fd.total_members AS TotalMembers,
         fd.share_capital AS TotalShareCapital,
         'Registration'            AS Module
  FROM application_registration ar
       LEFT JOIN society_contact_details scd ON scd.application_id = ar.application_id
       LEFT JOIN fees_details fd ON fd.application_id = ar.application_id
 UNION ALL
SELECT sa.amendment_id            AS ApplicationId,
       CAST(sa.amendment_id AS VARCHAR) AS ApplicationNumber,
       0                          AS StatusId,
       COALESCE(
        (SELECT asm.status_code 
           FROM application_workflow_history h
           JOIN application_workflow_status_master asm ON asm.status_id = h.to_status_id
          WHERE h.application_id = sa.amendment_id
          ORDER BY h.created_on DESC
          LIMIT 1),
        sa.status
       )                          AS CurrentStatusCode,
       NULL                       AS AssignedRole,
       sa.created_at              AS CreatedOn,
       sa.submitted_at            AS SubmittedOn,
       sm.society_name            AS ProposedSocietyName,
       NULL                       AS AreaOfOperations,
       NULL                       AS PrimaryContactPersonName,
       NULL                       AS ContactMobile,
       NULL                       AS SocietyEmail,
       NULL                       AS ProposedRegisteredAddress,
       NULL                       AS FeeAmount,
       NULL                       AS TotalMembers,
       NULL                       AS TotalShareCapital,
       'Amendment'                AS Module
  FROM society_amendments sa
       LEFT JOIN society_master sm ON sm.society_id = sa.society_id
UNION ALL
SELECT ac.calendar_id            AS ApplicationId,
       CAST(ac.calendar_id AS VARCHAR) AS ApplicationNumber,
       0                          AS StatusId,
       COALESCE(
        (SELECT asm.status_code 
           FROM application_workflow_history h
           JOIN application_workflow_status_master asm ON asm.status_id = h.to_status_id
          WHERE h.application_id = ac.calendar_id
          ORDER BY h.created_on DESC
          LIMIT 1),
        ac.status
       )                          AS CurrentStatusCode,
       NULL                       AS CreatedOn,
       NULL                       AS SubmittedOn,
       NULL                       AS ProposedSocietyName,
       NULL                       AS AssignedRole,
       NULL                       AS AreaOfOperations,
       NULL                       AS PrimaryContactPersonName,
       NULL                       AS ContactMobile,
       NULL                       AS SocietyEmail,
       NULL                       AS ProposedRegisteredAddress,
       NULL                       AS FeeAmount,
       NULL                       AS TotalMembers,
       NULL                       AS TotalShareCapital,
       'Audit Calendar'                AS Module
  FROM audit_calendar ac
       LEFT JOIN society_master sm ON sm.society_id = ac.society_id
 ORDER BY CreatedOn DESC
 LIMIT @Limit;";

        var rows = await connection.QueryAsync<WorkflowApplicationRow>(new CommandDefinition(
            sql,
            new { Limit = limit },
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<WorkflowApplicationRow?> GetApplicationByIdAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
SELECT * FROM (
    SELECT ar.application_id          AS ApplicationId,
           ar.application_number       AS ApplicationNumber,
           ar.status_id                AS StatusId,
           ar.current_status_code      AS CurrentStatusCode,
           ar.assigned_role            AS AssignedRole,
           ar.created_on               AS CreatedOn,
           ar.submitted_on             AS SubmittedOn,
           COALESCE(scd.proposed_society_name, 'Society Application') AS ProposedSocietyName,
           scd.area_of_operations      AS AreaOfOperations,
           scd.primary_contact_person_name AS PrimaryContactPersonName,
           scd.contact_mobile          AS ContactMobile,
           scd.society_email           AS SocietyEmail,
           scd.proposed_registered_address AS ProposedRegisteredAddress,
           fd.calculated_registration_fee AS FeeAmount,
           fd.total_members AS TotalMembers,
           fd.share_capital AS TotalShareCapital,
           'Registration'              AS Module
      FROM application_registration ar
           LEFT JOIN society_contact_details scd ON scd.application_id = ar.application_id
           LEFT JOIN fees_details fd ON fd.application_id = ar.application_id
     UNION ALL
    SELECT sa.amendment_id            AS ApplicationId,
           CAST(sa.amendment_id AS VARCHAR) AS ApplicationNumber,
           0                          AS StatusId,
       COALESCE(
        (SELECT asm.status_code 
           FROM application_workflow_history h
           JOIN application_workflow_status_master asm ON asm.status_id = h.to_status_id
          WHERE h.application_id = sa.amendment_id
          ORDER BY h.created_on DESC
          LIMIT 1),
        sa.status
       )                          AS CurrentStatusCode,
       NULL                       AS AssignedRole,
       sa.created_at              AS CreatedOn,
       sa.submitted_at            AS SubmittedOn,
       sm.society_name            AS ProposedSocietyName,
       scd.area_of_operations     AS AreaOfOperations,
       scd.primary_contact_person_name AS PrimaryContactPersonName,
       scd.contact_mobile         AS ContactMobile,
       scd.society_email          AS SocietyEmail,
       scd.proposed_registered_address AS ProposedRegisteredAddress,
       NULL                       AS FeeAmount,
       NULL                       AS TotalMembers,
       NULL                       AS TotalShareCapital,
       'Amendment'                AS Module
      FROM society_amendments sa
           LEFT JOIN society_master sm ON sm.society_id = sa.society_id
) AS CombinedCases
 WHERE ApplicationId = @ApplicationId
 LIMIT 1;";

        return await connection.QueryFirstOrDefaultAsync<WorkflowApplicationRow>(new CommandDefinition(
            sql,
            new { ApplicationId = applicationId },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyCollection<WorkflowHistoryRow>> GetWorkflowHistoryAsync(IEnumerable<Guid> applicationIds, CancellationToken cancellationToken)
    {
        var idList = applicationIds?
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

        if (idList is null || idList.Length == 0)
        {
            return Array.Empty<WorkflowHistoryRow>();
        }

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
SELECT
    h.application_id AS ApplicationId,
    h.history_id     AS HistoryId,
    fs.status_code   AS FromStatusCode,
    ts.status_code   AS ToStatusCode,
    h.created_on     AS ActionOn,
    h.action_comments AS Remarks
FROM application_workflow_history h
    LEFT JOIN application_workflow_status_master fs ON fs.status_id = h.from_status_id
    JOIN application_workflow_status_master ts ON ts.status_id = h.to_status_id
WHERE h.application_id = ANY(@ApplicationIds)
ORDER BY h.application_id, h.created_on;";

        var historyRows = await connection.QueryAsync<WorkflowHistoryRow>(new CommandDefinition(
            sql,
            new { ApplicationIds = idList },
            cancellationToken: cancellationToken));

        return historyRows.ToList();
    }

    public async Task<IReadOnlyCollection<WorkflowNoteRecord>> GetWorkflowNotesAsync(IEnumerable<Guid> applicationIds, CancellationToken cancellationToken)
    {
        var idList = applicationIds?
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

        if (idList is null || idList.Length == 0)
        {
            return Array.Empty<WorkflowNoteRecord>();
        }

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
SELECT
    note_id AS NoteId,
    application_id AS ApplicationId,
    visibility AS Visibility,
    message AS Message,
    created_by_user_id AS CreatedByUserId,
    created_by_name AS CreatedByName,
    created_on AS CreatedOn,
    updated_on AS UpdatedOn
FROM workflow_notes
WHERE application_id = ANY(@ApplicationIds)
ORDER BY application_id, created_on DESC;";

        var notes = await connection.QueryAsync<WorkflowNoteRecord>(new CommandDefinition(
            sql,
            new { ApplicationIds = idList },
            cancellationToken: cancellationToken));

        return notes.ToList();
    }

    public async Task<IReadOnlyCollection<WorkflowActionConfigRow>> GetWorkflowActionConfigsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            SELECT
                a.action_code AS ActionCode,
                a.action_name AS ActionName,
                fs.status_code AS FromStatusCode,
                ts.status_code AS ToStatusCode,
                a.assigned_permissions_id AS PermissionId,
                a.remarks_required AS RemarksRequired,
                a.requires_checklist AS RequiresChecklist,
                a.description AS Description
            FROM application_workflow_action_master a
                JOIN application_workflow_status_master fs ON fs.status_id = a.from_status_id
                JOIN application_workflow_status_master ts ON ts.status_id = a.to_status_id
                JOIN role_permissions rp ON rp.permission_id = a.assigned_permissions_id
                JOIN user_roles ur ON ur.role_id = rp.role_id
            WHERE a.is_active = TRUE
            AND fs.is_active = TRUE
            AND ts.is_active = TRUE
            AND ur.user_id = @UserId
            ORDER BY a.action_code, fs.sequence_no, fs.status_code;";

        var rows = await connection.QueryAsync<WorkflowActionConfigRow>(new CommandDefinition(
            sql,
            new { UserId = userId },
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<int> GetWorkflowStatusIdAsync(string statusCode, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"SELECT status_id FROM application_workflow_status_master WHERE status_code = @StatusCode;";
        var result = await connection.ExecuteScalarAsync<int?>(new CommandDefinition(
            sql,
            new { StatusCode = statusCode },
            cancellationToken: cancellationToken));

        if (!result.HasValue)
        {
            throw new InvalidOperationException($"Workflow status '{statusCode}' is not configured.");
        }

        return result.Value;
    }

    public async Task<int> GetWorkflowActionIdAsync(string actionCode, int fromStatusId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            SELECT action_id
              FROM application_workflow_action_master
             WHERE action_code = @ActionCode
               AND from_status_id = @FromStatusId;";

        var result = await connection.ExecuteScalarAsync<int?>(new CommandDefinition(
            sql,
            new { ActionCode = actionCode, FromStatusId = fromStatusId },
            cancellationToken: cancellationToken));

        if (!result.HasValue)
        {
            throw new InvalidOperationException($"Workflow action '{actionCode}' is not configured for the current status.");
        }

        return result.Value;
    }

    public async Task PersistWorkflowTransitionAsync(
        Guid applicationId,
        WorkflowTransitionPlan plan,
        int fromStatusId,
        int toStatusId,
        int actionId,
        Guid actorUserId,
        string? targetBusinessStatus,
        CancellationToken cancellationToken)
    {

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();

        var moduleCode = !string.IsNullOrEmpty(plan.Module) ? plan.Module.ToUpper() : "SOCIETY AMENDMENT";

        // _logger.LogCritical($"[DD DEBUG] Target Business Status: '{moduleCode}'");

        // // 2. Throw exception to STOP execution immediately (like 'die')
    //    throw new Exception($"[DD STOP] Target Business Status is: {moduleCode}");

        try
        {

            const string insertHistorySql = @"
                INSERT INTO application_workflow_history (
                    history_id,
                    application_id,
                    from_status_id,
                    to_status_id,
                    action_id,
                    from_user_id,
                    to_user_id,
                    action_comments,
                    created_on,
                    created_by,
                    module_code)
                VALUES (
                    @HistoryId,
                    @ApplicationId,
                    @FromStatusId,
                    @ToStatusId,
                    @ActionId,
                    @FromUserId,
                    @ToUserId,
                    @Comments,
                    @CreatedOn,
                    @CreatedBy,
                    @ModuleCode);";   

            await connection.ExecuteAsync(new CommandDefinition(
                insertHistorySql,
                new
                {
                    HistoryId = Guid.NewGuid(),
                    ApplicationId = applicationId,
                    FromStatusId = fromStatusId,
                    ToStatusId = toStatusId,
                    ActionId = actionId,
                    FromUserId = actorUserId == Guid.Empty ? (Guid?)null : actorUserId,
                    ToUserId = (Guid?)null,
                    Comments = plan.Remarks,
                    CreatedOn = plan.ActionOn,
                    CreatedBy = actorUserId == Guid.Empty ? Guid.Empty : actorUserId,
                    ModuleCode = moduleCode
                },
                transaction: transaction,
                cancellationToken: cancellationToken));

            // if (plan.IsAmendment)
            // {


                //*************** Update draft status moved to SocietyAmendmentRepository***************
                // Update society_amendments table for amendment workflow
                // const string updateAmendmentSql = @"
                //     UPDATE society_amendments
                //     SET status = @Status,
                //         is_locked = @IsLocked,
                //         updated_at = NOW(),
                //         updated_by = @UpdatedBy
                //     WHERE amendment_id = @AmendmentId;";

                // // Determine is_locked based on to_status
                // // RETURNED_SOCIETY = unlocked (false)
                // // All other statuses = locked (true)
                // // bool isLocked = !plan.ToStatus.Equals("AMEND_RETURNED_SOCIETY", StringComparison.OrdinalIgnoreCase);
                
                // // Use resolved business status passed from service
                // // string businessStatus = targetBusinessStatus ?? plan.ToStatus;
                // var amendmentUpdatedRows = await connection.ExecuteAsync(
                //     updateAmendmentSql,
                //     new
                //     {
                //         AmendmentId = applicationId,
                //         Status = targetBusinessStatus,
                //         IsLocked = plan.IsLocked,
                //         UpdatedBy = actorUserId == Guid.Empty ? Guid.Empty : actorUserId
                //     },
                //     transaction);
                // _logger.LogInformation(
                //     "Updated amendment {AmendmentId}: Status={Status}, IsLocked={IsLocked}, Rows={Rows}",
                //     applicationId, targetBusinessStatus, plan.IsLocked, amendmentUpdatedRows);
                // if (amendmentUpdatedRows == 0)
                // {
                //     throw new InvalidOperationException(
                //         $"Amendment {applicationId} not found while updating workflow status.");
                // }
            // }
            // else if{
            //      const string updateAuditCalendarSql = @"
            //     UPDATE audit_calendar SET status = @Status 
            //     where calendar_id = @CalendarId;";

            //     var auditCalendarUpdatedRows = await connection.ExecuteAsync(
            //         updateAuditCalendarSql,
            //         new
            //         {
            //             Status = status,
            //             CalendarId = calendarId
            //         },
            //         transaction
            //     );

            //     if (auditCalendarUpdatedRows == 0)
            //     {
            //         throw new InvalidOperationException(
            //             $"Audit Calendar {applicationId} not found while updating workflow status.");
            //     }
            //     transaction.Commit();
            // }
            
        //     else
        //     {
        //         const string updateRegistrationSql = @"
        //             UPDATE application_registration
        //             SET current_status_code = @ToStatusCode,
        //                 assigned_role = @AssignedRole,
        //                 status_id = @RegistrationStatusId,
        //                 last_updated_on = NOW(),
        //                 last_updated_by = @UpdatedBy
        //             WHERE application_id = @ApplicationId;";
        //         // var registrationStatusId = MapRegistrationStatusId(plan.ToStatus);
        //         var updatedRows = await connection.ExecuteAsync(
        //             updateRegistrationSql,
        //             new
        //             {
        //                 ApplicationId = applicationId,
        //                 ToStatusCode = plan.ToStatus,
        //                 AssignedRole = plan.AssignedRole,
        //                 RegistrationStatusId = plan.RegistrationStatusId,
        //                 UpdatedBy = actorUserId == Guid.Empty ? Guid.Empty : actorUserId
        //             },
        //             transaction);
        //         if (updatedRows == 0)
        //         {
        //             throw new InvalidOperationException(
        //                 $"Application {applicationId} not found while updating workflow status.");
        //         }
        //     }
        //         transaction.Commit();
            }
        catch (Exception ex)
        {
            transaction.Rollback();
            _logger.LogError(ex, "Error persisting workflow action {Action} for case {CaseId}", plan.ActionKey, applicationId);
            throw;
        }

        switch(moduleCode)
        {
            case "SOCIETY AMENDMENT":
                _societyAmendmentRepository.UpdateStatusAsync(applicationId, plan.ToStatus, actorUserId, DateTime.Now, transaction);
                break;
            case "APPLICATION REGISTRATION":
                _applicationRegistrationRepository.UpdateApplicationStatusAsync(applicationId, plan.ToStatus, plan.AssignedRole, plan.RegistrationStatusId, actorUserId, transaction);
                break;
                case "AUDIT CALENDAR":
                _auditCalendarRepository.UpdateDraftStatusAsync(applicationId, plan.ToStatus, transaction);
                    break;
            default:
                break;
        }
    }

    public async Task<WorkflowForwardedFileRecord> SaveForwardedFileAsync(
        WorkflowForwardedFileRecord record,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO workflow_forwarded_files (
                forward_id,
                application_id,
                forward_to,
                remarks,
                original_file_name,
                mime_type,
                storage_path,
                file_size_bytes,
                created_on,
                created_by)
            VALUES (
                @ForwardId,
                @ApplicationId,
                @ForwardTo,
                @Remarks,
                @OriginalFileName,
                @MimeType,
                @StoragePath,
                @FileSizeBytes,
                @CreatedOn,
                @CreatedBy)
            RETURNING
                forward_id AS ForwardId,
                application_id AS ApplicationId,
                forward_to AS ForwardTo,
                remarks AS Remarks,
                original_file_name AS OriginalFileName,
                mime_type AS MimeType,
                storage_path AS StoragePath,
                file_size_bytes AS FileSizeBytes,
                created_on AS CreatedOn,
                created_by AS CreatedBy;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        var forwardId = record.ForwardId == Guid.Empty ? Guid.NewGuid() : record.ForwardId;

        return await connection.QuerySingleAsync<WorkflowForwardedFileRecord>(new CommandDefinition(
            sql,
            new
            {
                ForwardId = forwardId,
                record.ApplicationId,
                record.ForwardTo,
                record.Remarks,
                record.OriginalFileName,
                record.MimeType,
                record.StoragePath,
                record.FileSizeBytes,
                record.CreatedOn,
                record.CreatedBy
            },
            cancellationToken: cancellationToken));
    }

    public async Task<WorkflowNoteRecord> InsertWorkflowNoteAsync(WorkflowNoteRecord note, CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO workflow_notes (
                note_id,
                application_id,
                visibility,
                message,
                created_by_user_id,
                created_by_name,
                created_on,
                updated_on)
            VALUES (
                @NoteId,
                @ApplicationId,
                @Visibility,
                @Message,
                @CreatedByUserId,
                @CreatedByName,
                @CreatedOn,
                @UpdatedOn)
            RETURNING
                note_id AS NoteId,
                application_id AS ApplicationId,
                visibility AS Visibility,
                message AS Message,
                created_by_user_id AS CreatedByUserId,
                created_by_name AS CreatedByName,
                created_on AS CreatedOn,
                updated_on AS UpdatedOn;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        var noteId = note.NoteId == Guid.Empty ? Guid.NewGuid() : note.NoteId;
        var createdOn = note.CreatedOn == default ? DateTime.UtcNow : note.CreatedOn;
        var updatedOn = note.UpdatedOn == default ? createdOn : note.UpdatedOn;
        var visibility = string.IsNullOrWhiteSpace(note.Visibility) ? "internal" : note.Visibility;
        var createdByName = string.IsNullOrWhiteSpace(note.CreatedByName) ? "Workflow User" : note.CreatedByName;

        return await connection.QuerySingleAsync<WorkflowNoteRecord>(new CommandDefinition(
            sql,
            new
            {
                NoteId = noteId,
                note.ApplicationId,
                Visibility = visibility,
                note.Message,
                note.CreatedByUserId,
                CreatedByName = createdByName,
                CreatedOn = createdOn,
                UpdatedOn = updatedOn
            },
            cancellationToken: cancellationToken));
    }

    private static async Task OpenConnectionAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        if (connection is DbConnection dbConnection)
        {
            await dbConnection.OpenAsync(cancellationToken);
        }
        else
        {
            connection.Open();
        }
    }

    public async Task RecordWorkflowHistoryAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        Guid applicationId,
        string oldStatusCode,
        string newStatusCode,
        Guid fromUserId,
        string? comments,
        string moduleCode)
    {
        // 1. Find status IDs
        const string getStatusIdSql = "SELECT status_id FROM application_workflow_status_master WHERE status_code = @StatusCode;";
        var fromStatusId = await connection.ExecuteScalarAsync<int?>(getStatusIdSql, new { StatusCode = oldStatusCode }, transaction);
        var toStatusId = await connection.ExecuteScalarAsync<int?>(getStatusIdSql, new { StatusCode = newStatusCode }, transaction);

        if (fromStatusId.HasValue && toStatusId.HasValue)
        {
            // 2. Find Action ID (fallback to deterministic choice if multiple exist)
            const string getActionIdSql = @"
                SELECT action_id 
                FROM application_workflow_action_master 
                WHERE from_status_id = @FromStatusId 
                  AND to_status_id = @ToStatusId
                ORDER BY action_code
                LIMIT 1;";
            
            var actionId = await connection.ExecuteScalarAsync<int?>(getActionIdSql, new { FromStatusId = fromStatusId.Value, ToStatusId = toStatusId.Value }, transaction);

            if (actionId.HasValue)
            {
                const string insertHistorySql = @"
                    INSERT INTO application_workflow_history (
                        history_id,
                        application_id,
                        from_status_id,
                        to_status_id,
                        action_id,
                        from_user_id,
                        to_user_id,
                        action_comments,
                        created_on,
                        created_by,
                        module_code)
                    VALUES (
                        @HistoryId,
                        @ApplicationId,
                        @FromStatusId,
                        @ToStatusId,
                        @ActionId,
                        @FromUserId,
                        @ToUserId,
                        @Comments,
                        NOW(),
                        @CreatedBy,
                        @ModuleCode);";

                await connection.ExecuteAsync(insertHistorySql, new
                {
                    HistoryId = Guid.NewGuid(),
                    ApplicationId = applicationId,
                    FromStatusId = fromStatusId.Value,
                    ToStatusId = toStatusId.Value,
                    ActionId = actionId.Value,
                    FromUserId = fromUserId,
                    ToUserId = (Guid?)null,
                    Comments = comments,
                    CreatedBy = fromUserId,
                    ModuleCode = moduleCode
                }, transaction);
            }
            else
            {
                _logger.LogWarning("No workflow action found for transition {OldStatus} -> {NewStatus}. History skipped.", oldStatusCode, newStatusCode);
            }
        }
        else
        {
            _logger.LogWarning("Status ID not found for {OldStatus} or {NewStatus}. History skipped.", oldStatusCode, newStatusCode);
        }
    }
}
