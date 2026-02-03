using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Extensions.Logging;

using SocietyAmendmentModel =
    RcsPunjabCoperateSociety.Models.SocietyAmendment.SocietyAmendment;

namespace RcsPunjabCoperateSociety.Repositories.SocietyAmendment
{
    public class SocietyAmendmentRepository : ISocietyAmendmentRepository
    {
        private readonly IDbConnection _connection;
        private readonly ILogger<SocietyAmendmentRepository> _logger;

        public SocietyAmendmentRepository(
            IDbConnection connection,
            ILogger<SocietyAmendmentRepository> logger)
        {
            _connection = connection;
            _logger = logger;
        }

        public async Task<Guid> InsertAmendmentAsync(SocietyAmendmentModel amendment)
        {
            const string sql = @"
                INSERT INTO society_amendments (
                    amendment_id,
                    society_id,
                    existing_clause_text,
                    proposed_clause_text,
                    justification_text,
                    general_meeting_date,
                    is_model_bye_law_adoption,
                    status,
                    is_locked,
                    created_by
                )
                VALUES (
                    @AmendmentId,
                    @SocietyId,
                    @ExistingClauseText,
                    @ProposedClauseText,
                    @JustificationText,
                    @GeneralMeetingDate,
                    @IsModelByeLawAdoption,
                    @Status,
                    @IsLocked,
                    @CreatedBy
                )
                RETURNING amendment_id;
            ";

            return await _connection.ExecuteScalarAsync<Guid>(sql, amendment);
        }

        public async Task UpdateAmendmentAsync(
            SocietyAmendmentModel amendment,
            Guid userId)
        {
            const string sql = @"
                UPDATE society_amendments
                SET
                    existing_clause_text = @ExistingClauseText,
                    proposed_clause_text = @ProposedClauseText,
                    justification_text = @JustificationText,
                    general_meeting_date = @GeneralMeetingDate,
                    is_model_bye_law_adoption = @IsModelByeLawAdoption,
                    updated_at = NOW(),
                    updated_by = @UserId
                WHERE amendment_id = @AmendmentId;
            ";

            await _connection.ExecuteAsync(sql, new
            {
                amendment.AmendmentId,
                amendment.ExistingClauseText,
                amendment.ProposedClauseText,
                amendment.JustificationText,
                amendment.GeneralMeetingDate,
                amendment.IsModelByeLawAdoption,
                UserId = userId
            });
        }

        public async Task UpdateStatusAsync(
            Guid amendmentId,
            string status,
            // bool isLocked,
            Guid userId,
            DateTime? submittedAt,
            IDbTransaction tx)
        {
            // _logger.LogInformation("[UpdateStatusAsync] Updating amendment {AmendmentId}: Status={Status}, IsLocked={IsLocked}", 
                // amendmentId, status, isLocked);
            //   is_locked = @IsLocked,
            const string sql = @"
                UPDATE society_amendments
                SET
                    status = @Status,
                  
                    submitted_at = COALESCE(@SubmittedAt, submitted_at),
                    updated_at = NOW(),
                    updated_by = @UserId
                WHERE amendment_id = @AmendmentId;
            ";

            var rowsAffected = await tx.Connection.ExecuteAsync(sql, new
            {
                AmendmentId = amendmentId,
                Status = status,
                // IsLocked = isLocked,
                SubmittedAt = submittedAt,
                UserId = userId
            }, tx);
            
            // _logger.LogInformation("[UpdateStatusAsync] SQL Update completed. Rows affected: {RowsAffected}", rowsAffected);
        }

        // public async Task UpdateDraftStatusAsync(
        //     Guid amendmentId,
        //     string status,
        //     bool isLocked,
        //     Guid updatedBy,
        //     IDbTransaction transaction)
        // {
        //     const string updateAmendmentSql = @"
        //             UPDATE society_amendments
        //             SET status = @Status,
        //                 is_locked = @IsLocked,
        //                 updated_at = NOW(),
        //                 updated_by = @UpdatedBy
        //             WHERE amendment_id = @AmendmentId;";

        //         // Determine is_locked based on to_status
        //         // RETURNED_SOCIETY = unlocked (false)
        //         // All other statuses = locked (true)
        //         // bool isLocked = !plan.ToStatus.Equals("AMEND_RETURNED_SOCIETY", StringComparison.OrdinalIgnoreCase);
                
        //         // Use resolved business status passed from service
        //         // string businessStatus = targetBusinessStatus ?? plan.ToStatus;
        //         var amendmentUpdatedRows = await connection.ExecuteAsync(
        //             updateAmendmentSql,
        //             new
        //             {
        //                 AmendmentId = applicationId,
        //                 Status = targetBusinessStatus,
        //                 IsLocked = plan.IsLocked,
        //                 UpdatedBy = actorUserId == Guid.Empty ? Guid.Empty : actorUserId
        //             },
        //             transaction);
        //         _logger.LogInformation(
        //             "Updated amendment {AmendmentId}: Status={Status}, IsLocked={IsLocked}, Rows={Rows}",
        //             applicationId, targetBusinessStatus, plan.IsLocked, amendmentUpdatedRows);
        //         if (amendmentUpdatedRows == 0)
        //         {
        //             throw new InvalidOperationException(
        //                 $"Amendment {applicationId} not found while updating workflow status.");
        //         }
        //         transaction.Commit();
        // }


        public async Task<SocietyAmendmentModel?> GetByIdAsync(Guid amendmentId)
        {
            return await _connection.QueryFirstOrDefaultAsync<SocietyAmendmentModel>(
                "SELECT * FROM society_amendments WHERE amendment_id = @id",
                new { id = amendmentId });
        }

        public async Task<SocietyAmendmentModel?> GetLatestBySocietyAsync(Guid societyId)
        {
            return await _connection.QueryFirstOrDefaultAsync<SocietyAmendmentModel>(
                @"SELECT *
                  FROM society_amendments
                  WHERE society_id = @societyId
                  ORDER BY created_at DESC
                  LIMIT 1",
                new { societyId });
        }

        public async Task<IEnumerable<SocietyAmendmentModel>> GetBySocietyIdAsync(Guid societyId)
        {
            return await _connection.QueryAsync<SocietyAmendmentModel>(
                @"SELECT *
                  FROM society_amendments
                  WHERE society_id = @societyId
                  ORDER BY created_at DESC",
                new { societyId });
        }

        public async Task<IEnumerable<SocietyAmendmentModel>> GetAllSubmittedAsync()
        {
            return await _connection.QueryAsync<SocietyAmendmentModel>(
                @"SELECT *
                  FROM society_amendments
                  WHERE status = 'SUBMITTED'
                  ORDER BY submitted_at DESC");
        }

        public async Task<string?> GetStatusForUpdateAsync(
            Guid amendmentId,
            IDbTransaction tx)
        {
            return await tx.Connection.ExecuteScalarAsync<string>(
                @"SELECT status
                  FROM society_amendments
                  WHERE amendment_id = @AmendmentId
                  FOR UPDATE",
                new { AmendmentId = amendmentId },
                tx);
        }

        public async Task<int?> GetCurrentWorkflowStatusIdAsync(
            Guid amendmentId,
            IDbTransaction? tx = null)
        {
            var connection = tx?.Connection ?? _connection;
            return await connection.ExecuteScalarAsync<int?>(
                @"SELECT to_status_id
                  FROM application_workflow_history
                  WHERE application_id = @AmendmentId
                  ORDER BY created_on DESC
                  LIMIT 1",
                new { AmendmentId = amendmentId },
                tx);
        }

        public async Task<string?> GetLatestWorkflowStatusCodeAsync(Guid amendmentId)
        {
            // Direct query to get the CODE associated with the latest history ID
            const string sql = @"
                SELECT m.status_code
                FROM application_workflow_history h
                JOIN application_workflow_status_master m ON h.to_status_id = m.status_id
                WHERE h.application_id = @AmendmentId
                ORDER BY h.created_on DESC
                LIMIT 1";

            return await _connection.ExecuteScalarAsync<string?>(sql, new { AmendmentId = amendmentId });
        }

        public async Task<int> GetWorkflowStatusIdByCodeAsync(
            string statusCode,
            IDbTransaction tx)
        {
            return await tx.Connection.ExecuteScalarAsync<int>(
                @"SELECT status_id
                  FROM application_workflow_status_master
                  WHERE status_code = @StatusCode
                    AND is_active = TRUE",
                new { StatusCode = statusCode },
                tx);
        }

        public async Task<WorkflowActionRecord> GetWorkflowActionAsync(
            string actionCode,
            int? fromStatusId,
            IDbTransaction tx)
        {
            // Use transaction's connection if available, otherwise use repository's connection
            var connection = tx?.Connection ?? _connection;
            
            var action = await connection.QueryFirstOrDefaultAsync<WorkflowActionRecord>(
                @"SELECT a.action_id AS ActionId,
                         a.from_status_id AS FromStatusId,
                         a.to_status_id AS ToStatusId,
                         a.assigned_permissions_id AS PermissionId,
                         a.remarks_required AS RemarksRequired,
                         p.permission_key AS PermissionKey
                  FROM application_workflow_action_master a
                  LEFT JOIN permissions p ON a.assigned_permissions_id = p.id
                  WHERE a.action_code = @ActionCode
                    AND (a.from_status_id = @FromStatusId OR a.from_status_id IS NULL)
                    AND a.is_active = TRUE",
                new { ActionCode = actionCode, FromStatusId = fromStatusId },
                tx);

            if (action == null)
                throw new InvalidOperationException("Invalid workflow action.");

            return action;
        }

        public async Task InsertWorkflowHistoryAsync(
            Guid amendmentId,
            int? fromStatusId,
            int toStatusId,
            int actionId,
            Guid userId,
            string? remarks,
            IDbTransaction tx)
        {
            await tx.Connection.ExecuteAsync(
                @"INSERT INTO application_workflow_history (
                    application_id,
                    from_status_id,
                    to_status_id,
                    action_id,
                    from_user_id,
                    action_comments,
                    created_by,
                    module_code
                )
                VALUES (
                    @AmendmentId,
                    @FromStatusId,
                    @ToStatusId,
                    @ActionId,
                    @UserId,
                    @Remarks,
                    @UserId,
                    'SOCIETY_AMENDMENT'
                )",
                new
                {
                    AmendmentId = amendmentId,
                    FromStatusId = fromStatusId,
                    ToStatusId = toStatusId,
                    ActionId = actionId,
                    UserId = userId,
                    Remarks = remarks
                },
                tx);
        }

        public async Task<string?> GetLatestRemarksAsync(Guid amendmentId)
        {
            const string sql = @"
                SELECT action_comments
                FROM application_workflow_history
                WHERE application_id = @AmendmentId
                  AND action_comments IS NOT NULL
                  AND action_comments != ''
                ORDER BY created_on DESC
                LIMIT 1;
            ";

            return await _connection.QueryFirstOrDefaultAsync<string?>(sql, new { AmendmentId = amendmentId });
        }
    }

    public sealed class WorkflowActionRecord
    {
        public int ActionId { get; init; }
        public int? FromStatusId { get; init; }
        public int ToStatusId { get; init; }
        public Guid PermissionId { get; init; }
        public bool RemarksRequired { get; init; }
        public string? PermissionKey { get; init; }
    }
}
