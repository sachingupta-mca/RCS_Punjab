using Dapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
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

        public async Task<IEnumerable<InspectorAuditCalendar>> GetCalendarList(long? societyId, long circleIds, string SrAuditorstatus, string AuditOfficerStatus, DateTime? fromDate, DateTime? toDate, int page, int size)
        {
            try
            {
                string sql = @"
                SELECT 
                a.calendar_id As CalendarId,
                a.financial_year AS FinancialYear,
                a.scheduled_month AS ScheduledMonth,
                a.status AS SrAuditorStatus,
                a.actual_audit_date AS ActualAuditDate,
                a.srauditor_audit_date AS SrAuditorAuditDate,
                a.auditofficer_audit_date AS AuditOfficerAuditDate,
                a.statusbyauditofficer AS AuditOfficerStatus,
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
                (@SrAuditorstatus IS NULL OR a.status = @SrAuditorstatus)
                AND
                (@AuditOfficerStatus IS NULL OR a.statusbyauditofficer = @AuditOfficerStatus)
                AND
                (@societyId IS NULL OR a.society_id = @societyId)
                AND (@circleIds = -1 OR a.circle_id = @circleIds)
               
                ORDER BY a.actual_audit_date;
                        ";
                return await _db.QueryAsync<InspectorAuditCalendar>(sql, new
                {
                    societyId,
                    circleIds,
                    SrAuditorstatus,
                    AuditOfficerStatus,
                    fromDate,
                    toDate,
                    skip = (page - 1) * size,
                    take = size
                });
            }
            catch (Exception ex)
            {
                throw;
            }
            
        }

        public async Task InsertDraftAsync(AuditCalendarDto dto)
        {
            try
            {
                string sql = @"
            INSERT INTO audit_calendar 
            (society_id, circle_id, financial_year, scheduled_month, inspector_id, To_scheduled_month)
            VALUES 
            (@SocietyId, @CircleId, @FinancialYear, @FromScheduledMonth, @UserId, @ToScheduledMonth);
            ";

                await _db.ExecuteAsync(sql, new
                {
                    dto.SocietyId,
                    dto.CircleId,
                    dto.FinancialYear,
                    dto.FromScheduledMonth,
                    dto.UserId,
                    dto.ToScheduledMonth,
                });
            }
            catch(Exception ex)
            {
                throw;
            }
            
        }

        public async Task UpdateDraftAsync(AuditCalendarDto dto)
        {
            try
            {
                string sql = @"
                UPDATE audit_calendar
                SET
                society_id      = COALESCE(@SocietyId, society_id),
                circle_id       = COALESCE(@CircleId, circle_id),
                financial_year  = COALESCE(@FinancialYear, financial_year),
                scheduled_month = COALESCE(@FromScheduledMonth, scheduled_month),
                inspector_id    = COALESCE(@UserId, inspector_id),
                To_scheduled_month = COALESCE(@ToScheduledMonth, To_scheduled_month)
                WHERE calendar_id = @CalendarId;
                ";
                await _db.ExecuteAsync(sql, new
                {
                    dto.SocietyId,
                    dto.CircleId,
                    dto.FinancialYear,
                    dto.FromScheduledMonth,
                    dto.UserId,
                    dto.ToScheduledMonth,
                    dto.CalendarId,
                });
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task DeleteAsync(long id)
        {
            try
            {
                string sql = @"
                UPDATE audit_calendar
                set
                cross_audit_flag = false
                WHERE calendar_id = @id";

                await _db.ExecuteAsync(sql, new { id });
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task UpdateDraftStatusAsync(StatusAuditCalendarDto dto)
        {
            try
            {
                string sql = @"
                 UPDATE audit_calendar
                 SET 
                     status = CASE 
                                 WHEN status = 'DRAFT' THEN @Status
                                 ELSE status
                              END,
                     srauditor_id = CASE 
                                       WHEN status = 'DRAFT' THEN @UserId
                                       ELSE srauditor_id
                                    END,
                     srauditor_audit_date = CASE 
                                               WHEN status = 'DRAFT' THEN NOW()
                                               ELSE srauditor_audit_date
                                            END,
                     statusbyauditofficer = CASE 
                                                WHEN status <> 'DRAFT' THEN @Status
                                                ELSE statusbyauditofficer
                                            END,
                     auditofficer = CASE 
                                       WHEN status <> 'DRAFT' THEN @UserId
                                       ELSE auditofficer
                                    END,
                     auditofficer_audit_date = CASE 
                                                   WHEN status <> 'DRAFT' THEN NOW()
                                                   ELSE auditofficer_audit_date
                                                END
                 WHERE calendar_id = @CalendarId;
            ";

                await _db.ExecuteAsync(sql, new
                {
                    CalendarId = dto.CalendarId,
                    Status = dto.Status,
                    UserId = dto.UserId,
                });
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task UpdateReportTypeAsync(ReportAuditCalendarDto dto)
        {
            try
            {
                string sql = @"
                 UPDATE audit_calendar
                 SET 
                    report_type = @Status
                 WHERE calendar_id = @CalendarId;
            ";

                await _db.ExecuteAsync(sql, new
                {
                    CalendarId = dto.CalendarId,
                    Status = dto.ReportType,
                    UserId = dto.UserId,
                });
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<CalendarStatus> GetStatusAsync(long calendarId)
        {
            try
            {
                string sql = "SELECT status FROM audit_calendar WHERE calendar_id = @calendarId";
                var statusStr = await _db.ExecuteScalarAsync<string>(sql, new { calendarId });
                if (string.IsNullOrEmpty(statusStr))
                    throw new Exception("Calendar entry not found");

                return Enum.Parse<CalendarStatus>(statusStr, true);
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<long> GetSocietyIdByCalendarIdAsync(long calendarId)
        {
            try
            {
                string sql = "SELECT society_id FROM audit_calendar WHERE calendar_id = @calendarId";
                return await _db.ExecuteScalarAsync<long>(sql, new { calendarId });
            }
            catch (Exception ex)
            {
                throw;
            }
        }
    }
}
