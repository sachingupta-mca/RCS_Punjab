using Dapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using System.Data;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class AuditCalendarRepository : IAuditCalendarRepository
    {
        private readonly IDbConnection _db;

        public AuditCalendarRepository(IDbConnection db)
        {
            _db = db;
        }

        public async Task<IEnumerable<AuditCalendarDto>> GetCalendarList(string fy, List<long> circleIds,
            List<string> statuses, int? month, int page, int size)
        {
            string sql = @"
            SELECT ac.calendar_id AS CalendarId,
                   ms.society_name AS SocietyName,
                   ac.financial_year,
                   ac.scheduled_month,
                   ac.status
            FROM audit_calendar ac
            JOIN master_societies ms ON ac.society_id = ms.society_id
            WHERE (@fy IS NULL OR ac.financial_year = @fy)
              AND (COALESCE(@circleIds) IS NULL OR ac.circle_id = ANY(@circleIds))
              AND (COALESCE(@statuses) IS NULL OR ac.status = ANY(@statuses))
              AND (@month IS NULL OR ac.scheduled_month = @month)
            ORDER BY ac.scheduled_month
            OFFSET @skip LIMIT @take";

            return await _db.QueryAsync<AuditCalendarDto>(sql, new
            {
                fy,
                circleIds = circleIds?.ToArray(),
                statuses = statuses?.ToArray(),
                month,
                skip = (page - 1) * size,
                take = size
            });
        }

        public async Task UpsertDraftAsync(string fy, Guid inspectorId)
        {
            string sql = @"
            INSERT INTO audit_calendar (calendar_id, society_id, circle_id, financial_year, inspector_id)
            SELECT gen_random_uuid(), society_id, circle_id, @fy, @inspectorId
            FROM master_societies
            WHERE circle_id IN (
                SELECT circle_id FROM circle_inspector_map WHERE inspector_id = @inspectorId
            )
            ON CONFLICT (society_id, financial_year) DO NOTHING;
        ";

            await _db.ExecuteAsync(sql, new { fy, inspectorId });
        }

        public async Task ForwardAsync(Guid id, Guid srAuditorId, string comments)
        {
            string sql = @"
            UPDATE audit_calendar 
            SET status = 'PENDING_AUDIT_OFFICER',
                srauditor_id = @srAuditorId,
                comments = @comments,
                sraudit_date = now()
            WHERE calendar_id = @id";

            await _db.ExecuteAsync(sql, new { id, srAuditorId, comments });
        }

        public async Task RejectAsync(Guid id, Guid srAuditorId, string comments)
        {
            string sql = @"
            UPDATE audit_calendar 
            SET status = 'REJECTED',
                srauditor_id = @srAuditorId,
                rejection_reason = @comments
            WHERE calendar_id = @id";

            await _db.ExecuteAsync(sql, new { id, srAuditorId, comments });
        }

        public async Task ApproveAsync(Guid id, Guid auditOfficerId, string comments)
        {
            string sql = @"
            UPDATE audit_calendar 
            SET status = 'APPROVED',
                auditofficer = @auditOfficerId,
                comments = @comments
            WHERE calendar_id = @id";

            await _db.ExecuteAsync(sql, new { id, auditOfficerId, comments });
        }

        public async Task RejectByOfficerAsync(Guid id, Guid auditOfficerId, string comments)
        {
            string sql = @"
            UPDATE audit_calendar 
            SET status = 'REJECTED',
                auditofficer = @auditOfficerId,
                rejection_reason = @comments
            WHERE calendar_id = @id";

            await _db.ExecuteAsync(sql, new { id, auditOfficerId, comments });
        }

        public async Task SubmitChangeRequest(Guid id, Guid inspectorId, int toMonth, string reason)
        {
            string sql = @"
            INSERT INTO audit_calendar_change_request
            (change_req_id, calendar_id, requested_by_id, from_month, to_month, reason)
            SELECT gen_random_uuid(), @id, @inspectorId, scheduled_month, @toMonth, @reason
            FROM audit_calendar WHERE calendar_id = @id";

            await _db.ExecuteAsync(sql, new { id, inspectorId, toMonth, reason });
        }

        public async Task DecideChangeRequest(Guid reqId, Guid officerId, bool approve, string comments)
        {
            string sql = @"
            UPDATE audit_calendar_change_request
            SET status = CASE WHEN @approve THEN 'APPROVED' ELSE 'REJECTED' END,
                decision_by_id = @officerId,
                decision_at = now()
            WHERE change_req_id = @reqId";

            await _db.ExecuteAsync(sql, new { reqId, officerId, approve, comments });
        }

        public async Task UpdateActualDate(Guid id, DateTime actualDate, Guid inspectorId)
        {
            string sql = @"
            UPDATE audit_calendar
            SET actual_audit_date = @actualDate
            WHERE calendar_id = @id 
              AND inspector_id = @inspectorId";

            await _db.ExecuteAsync(sql, new { id, actualDate, inspectorId });
        }
    }

}
