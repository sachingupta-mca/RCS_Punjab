using Dapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using System.Data;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class AuditCalendarWorkflowRepository : IAuditCalendarWorkflowRepository
    {
        private readonly IDbConnection _db;
        public AuditCalendarWorkflowRepository(IDbConnection db)
        {
            _db = db;
        }
        public async Task<IEnumerable<SrAuditorAuditCalendar>> GetSrAuditorCalendarList(long? societyId, long circleIds, string status, DateOnly? fromDate, DateOnly? toDate, int page, int size)
        {
            try
            {
                string sql = @"
                SELECT 
                a.calendar_id As CalendarId,
                a.financial_year AS FinancialYear,
                a.scheduled_month AS ScheduledMonth,
                a.status AS Status,
                a.actual_audit_date AS ActualAuditDate,
                a.srauditor_audit_date AS SrAuditorAuditDate,
                s.proposed_society_name AS ProposedSocietyName,
                s.type_of_society_id,
                t.type_id,
                t.type_name AS SocietyTypeName,
                c.circle_id,
                c.circle_name AS CircleName
                FROM audit_calendar a
                LEFT JOIN societies soc ON a.society_id = soc.id
                LEFT JOIN society_contact_details s ON soc.application_id = s.application_id
                LEFT JOIN type_of_society t ON s.type_of_society_id = t.type_id
                LEFT JOIN circles_master c ON a.circle_id = c.circle_id
                WHERE
                (@status IS NULL OR a.status = @status)
                AND
                (@societyId IS NULL OR a.society_id = @societyId)
                AND (@circleIds = -1 OR a.circle_id = @circleIds)
              
                ORDER BY a.actual_audit_date;
                        ";
                return await _db.QueryAsync<SrAuditorAuditCalendar>(sql, new
                {
                    societyId,
                    circleIds,
                    status,
                    fromDate,
                    toDate,
                    skip = (page - 1) * size,
                    take = size
                });
            }
            catch (Exception ex)
            {
                throw ex;
            }
            
        }

        public async Task<IEnumerable<AuditOfficerAuditCalendar>> GetAuditOfficerCalendarList(long? societyId, long circleIds, string statusbyauditofficer, DateTime? fromDate, DateTime? toDate, int page, int size)
        {
            try
            {
                string sql = @"
                    SELECT 
                    a.calendar_id As CalendarId,
                    a.financial_year AS FinancialYear,
                    a.scheduled_month AS ScheduledMonth,
                    a.status AS StatusBySrAuditor,
                    a.statusbyauditofficer AS StatusByAuditOfficer,
                    a.actual_audit_date AS ActualAuditDate,
                    a.auditofficer_audit_date As AuditOfficerDate,
                    s.proposed_society_name AS ProposedSocietyName,
                    s.type_of_society_id,
                    t.type_id,
                    t.type_name AS SocietyTypeName,
                    c.circle_id,
                    c.circle_name AS CircleName
                    FROM audit_calendar a
                    LEFT JOIN societies soc ON a.society_id = soc.id
                    LEFT JOIN society_contact_details s ON soc.application_id = s.application_id
                    LEFT JOIN type_of_society t ON s.type_of_society_id = t.type_id
                    LEFT JOIN circles_master c ON a.circle_id = c.circle_id
                    WHERE
                    (a.status != 'DRAFT' AND a.status != 'REJECT')
                    AND
                    (@statusbyauditofficer is null or a.statusbyauditofficer = @statusbyauditofficer)
                    AND
                    (@societyId IS NULL OR a.society_id = @societyId)
                    AND (@circleIds = -1 OR a.circle_id = @circleIds)
                    
                    ORDER BY a.actual_audit_date;
                ";
                return await _db.QueryAsync<AuditOfficerAuditCalendar>(sql, new
                {
                    societyId,
                    circleIds,
                    statusbyauditofficer,
                    fromDate,
                    toDate,
                    skip = (page - 1) * size,
                    take = size
                });
            }
            catch(Exception ex)
            {
                throw;
            }
        }
        public async Task InsertCalendarChangeRequest(AuditChangeRequestDto dto)
        {
            try
            {
                string sql = @"
                INSERT INTO audit_calendar_change_request
                (calendar_id, requested_by_id, from_month, to_month, reason, financial_year)
                VALUES (@CalendarId, @UserId, @FromMonth, @ToMonth, @Reason, @FinancialYear)
                
                ";

                await _db.ExecuteAsync(sql, new
                {
                    dto.CalendarId,
                    dto.UserId,
                    dto.Status,
                    dto.FromMonth,
                    dto.ToMonth,
                    dto.Reason,
                    dto.FinancialYear,
                });
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task UpdateChangeRequestStatusAsync(ChangeRequestApproval dto)
        {
            try
            {
                string sql = @"
                UPDATE audit_calendar_change_request
                set
                status = @Status,
                decision_by_id = @UserId
                WHERE change_req_id = @ChangeRequestId";

                await _db.ExecuteAsync(sql, new {
                    dto.Status,
                    dto.UserId,
                    dto.ChangeRequestId,
                });
            }
            catch (Exception ex)
            {
                throw;
            }
        }
        public async Task<IEnumerable<AuditCalendarChangeRequest>> GetAuditOfficerChangeRequestList(string status, int page, int size)
        {
            try
            {
                string sql = @"
                    SELECT
                    a.change_req_id AS RequestId,
                    a.calendar_id AS CalendarId,
                    a.financial_year AS FinancialYear,
                    a.requested_by_id AS InspectorId,
                    a.decision_by_id AS AuditOfficer,
                    a.from_month AS FromMonth,
                    a.to_month AS ToMonth,
                    a.reason AS Reason,
                    a.status AS Status,
                    a.created_at AS CreatedDate,
                    ru.name AS RequestedByName,
                    du.name AS DecisionByName,
                    t.type_name AS SocietyName
                    FROM audit_calendar_change_request a
                    LEFT JOIN audit_calendar ac ON a.calendar_id = ac.calendar_id
                    LEFT JOIN societies soc ON ac.society_id = soc.id
                    LEFT JOIN society_contact_details scd ON soc.application_id = scd.application_id
                    LEFT JOIN type_of_society t ON scd.type_of_society_id = t.type_id
                    LEFT JOIN users ru ON a.requested_by_id = ru.id
                    LEFT JOIN users du ON a.decision_by_id = du.id
                    WHERE
                    (@status IS NULL OR a.status = @status)
                    
                    ORDER BY a.created_at;
                   ";
                return await _db.QueryAsync<AuditCalendarChangeRequest>(sql, new
                {
                    status, 
                    skip = (page - 1) * size,
                    take = size
                });
            }
            catch (Exception ex)
            {
                throw ex;
            }

        }
    }
}
