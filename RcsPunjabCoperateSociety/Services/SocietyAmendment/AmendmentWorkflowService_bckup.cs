using Dapper;
using System.Data;

namespace RcsPunjabCoperateSociety.Services.SocietyAmendment
{
    public class AmendmentWorkflowService
    {
        private readonly IDbConnection _db;

        public AmendmentWorkflowService(IDbConnection db)
        {
            _db = db;
        }

        // =========================================================
        // ENTRY POINT — MUST BE CALLED WITH EXISTING TRANSACTION
        // =========================================================
        public async Task ExecuteAsync(
            Guid amendmentId,
            int actionId,
            Guid userId,
            IDbTransaction tx,
            string? remarks = null)
        {
            await ExecuteInternalAsync(
                amendmentId,
                actionId,
                userId,
                tx,
                remarks
            );
        }

        // =========================================================
        // INTERNAL CORE LOGIC (NO TRANSACTION CREATION HERE)
        // =========================================================
        private async Task ExecuteInternalAsync(
            Guid amendmentId,
            int actionId,
            Guid userId,
            IDbTransaction tx,
            string? remarks)
        {
            // ------------------------------------
            // 1. Get current workflow status
            // ------------------------------------
            var fromStatusId = await tx.Connection.ExecuteScalarAsync<int?>(@"
                SELECT to_status_id
                FROM application_workflow_history
                WHERE application_id = @AmendmentId
                  AND module_code = 'SOCIETY_AMENDMENT'
                ORDER BY created_on DESC
                LIMIT 1;
            ", new { AmendmentId = amendmentId }, tx);

            // ------------------------------------
            // 2. FIRST workflow transition
            //    (Draft never enters workflow)
            // ------------------------------------
            if (fromStatusId == null)
            {
                fromStatusId = await tx.Connection.ExecuteScalarAsync<int>(@"
                    SELECT status_id
                    FROM application_workflow_status_master
                    WHERE status_code = 'WF_START'
                      AND is_active = true;
                ", transaction: tx);
            }

            // ------------------------------------
            // 3. Resolve workflow action
            // ------------------------------------
            var action = await tx.Connection.QuerySingleOrDefaultAsync<
                (int ActionId, int FromStatusId, int ToStatusId, Guid PermissionId)
            >(@"
                SELECT action_id, from_status_id, to_status_id,  assigned_permissions_id
                FROM application_workflow_action_master
                WHERE action_id = @ActionId
                  AND from_status_id = @FromStatusId
                  AND is_active = true;
            ",
            new
            {
                ActionId = actionId,
                FromStatusId = fromStatusId
            },
            tx);

            if (action.ActionId == 0)
                throw new InvalidOperationException(
                    $"Invalid workflow action {actionId} for status {fromStatusId}");

            // ------------------------------------
            // 4. Permission check
            // ------------------------------------
            var userPermissions = await tx.Connection.QueryAsync<Guid>(@"
                SELECT assigned_permissions_id
                FROM role_permissions rp
                JOIN user_roles ur ON ur.role_id = rp.role_id
                WHERE ur.user_id = @UserId;
            ", new { UserId = userId }, tx);

            // 😥😥😥Uncomment this only after when user validation starts working😥😥
            // DEV MODE: skip permission check
            // if (!userPermissions.Contains(action.PermissionId))
            //     throw new UnauthorizedAccessException("Permission denied.");

            // ------------------------------------
            // 5. Insert workflow history
            // ------------------------------------
            await tx.Connection.ExecuteAsync(@"
                INSERT INTO application_workflow_history
                (
                    application_id,
                    from_status_id,
                    to_status_id,
                    action_id,
                    from_user_id,
                    action_comments,
                    created_by,
                    module_code
                )
                VALUES
                (
                    @AmendmentId,
                    @FromStatusId,
                    @ToStatusId,
                    @ActionId,
                    @UserId,
                    @Remarks,
                    @UserId,
                    'SOCIETY_AMENDMENT'
                );
            ",
            new
            {
                AmendmentId = amendmentId,
                FromStatusId = fromStatusId,
                ToStatusId = action.ToStatusId,
                ActionId = action.ActionId,
                UserId = userId,
                Remarks = remarks
            },
            tx);
        }
    }
}
