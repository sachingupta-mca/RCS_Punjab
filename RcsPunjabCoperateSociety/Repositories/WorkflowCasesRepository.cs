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

namespace RcsPunjabCoperateSociety.Repositories;

public class WorkflowCasesRepository : IWorkflowCasesRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<WorkflowCasesRepository> _logger;

    public WorkflowCasesRepository(IDbConnectionFactory connectionFactory, ILogger<WorkflowCasesRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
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
         scd.proposed_registered_address AS ProposedRegisteredAddress
  FROM application_registration ar
       LEFT JOIN society_contact_details scd ON scd.application_id = ar.application_id
 ORDER BY ar.created_on DESC
 LIMIT @Limit;";

        var rows = await connection.QueryAsync<WorkflowApplicationRow>(new CommandDefinition(
            sql,
            new { Limit = limit },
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
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();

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
                    created_by)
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
                    @CreatedBy);";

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
                    CreatedBy = actorUserId == Guid.Empty ? Guid.Empty : actorUserId
                },
                transaction: transaction,
                cancellationToken: cancellationToken));

            const string updateRegistrationSql = @"
                UPDATE application_registration
                   SET current_status_code = @ToStatusCode,
                       assigned_role = @AssignedRole,
                       status_id = @RegistrationStatusId,
                       last_updated_on = NOW(),
                       last_updated_by = @UpdatedBy
                 WHERE application_id = @ApplicationId;";

            var registrationStatusId = MapRegistrationStatusId(plan.ToStatus);
            var updatedRows = await connection.ExecuteAsync(new CommandDefinition(
                updateRegistrationSql,
                new
                {
                    ApplicationId = applicationId,
                    ToStatusCode = plan.ToStatus,
                    AssignedRole = plan.AssignedRole,
                    RegistrationStatusId = registrationStatusId,
                    UpdatedBy = actorUserId == Guid.Empty ? Guid.Empty : actorUserId
                },
                transaction: transaction,
                cancellationToken: cancellationToken));

            if (updatedRows == 0)
            {
                throw new InvalidOperationException($"Application {applicationId} not found while updating workflow status.");
            }

            transaction.Commit();
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            _logger.LogError(ex, "Error persisting workflow action {Action} for case {CaseId}", plan.ActionKey, applicationId);
            throw;
        }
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
}
