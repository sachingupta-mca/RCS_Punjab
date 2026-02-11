using Dapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using System.Data;
using System.Data.Common;
using RcsPunjabCoperateSociety.Helpers;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class AuditCalendarRepository : IAuditCalendarRepository
    {
        private readonly IDbConnection _db;
        private readonly IDbConnectionFactory _connectionFactory;

        public AuditCalendarRepository(IDbConnection db, IDbConnectionFactory connectionFactory)
        {
            _db = db;
            _connectionFactory = connectionFactory;
        }

        public async Task<IEnumerable<InspectorAuditCalendar>> GetCalendarList(int page, int size, string? search, Guid? societyId, string? financialYear, int? scheduledMonth, string? status, DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                string sql = @"
                    SELECT DISTINCT
                        a.calendar_id AS CalendarId,
                        a.society_id AS SocietyId,
                        a.financial_year AS FinancialYear,
                        a.scheduled_month AS ScheduledMonth,
                        a.actual_audit_date AS ActualAuditDate,
                        a.status AS Status,
                        a.assigned_inspector_id AS AssignedInspectorId,

                        sm.society_name AS ProposedSocietyName,
                        sm.type_of_society_id AS TypeOfSocietyId,
                        t.type_name AS SocietyTypeName,
                        sm.block_id AS BlockId,
                        b.name AS BlockName

                    FROM audit_calendar a
                    INNER JOIN society_master sm ON a.society_id = sm.society_id
                    LEFT JOIN type_of_society t ON sm.type_of_society_id = t.type_id
                    LEFT JOIN block_master b ON sm.block_id = b.block_code
                    
                    WHERE 
                        (@societyId IS NULL OR a.society_id = @societyId)
                        AND (@financialYear IS NULL OR a.financial_year = @financialYear)
                        AND (@scheduledMonth IS NULL OR a.scheduled_month = @scheduledMonth)
                        AND (@status IS NULL OR a.status = @status)
                        AND (@fromDate::timestamp IS NULL OR a.actual_audit_date >= @fromDate::timestamp)
                        AND (@toDate::timestamp IS NULL OR a.actual_audit_date <= @toDate::timestamp)
                        AND (@search IS NULL OR sm.society_name ILIKE '%' || @search || '%')

                    ORDER BY a.actual_audit_date DESC
                    OFFSET @skip LIMIT @take;
                ";

                return await _db.QueryAsync<InspectorAuditCalendar>(sql, new
                {
                    societyId,
                    financialYear,
                    scheduledMonth,
                    status,
                    fromDate,
                    toDate,
                    search,
                    skip = (page - 1) * size,
                    take = size
                });
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<(IEnumerable<InspectorAuditCalendar> Data, int TotalCount)> GetCalendarListPaged(int page, int size, string? search, Guid? societyId, string? financialYear, int? scheduledMonth, string? status, DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                string whereClause = @"
                    WHERE 
                        (@societyId IS NULL OR a.society_id = @societyId)
                        AND (@financialYear IS NULL OR a.financial_year = @financialYear)
                        AND (@scheduledMonth IS NULL OR a.scheduled_month = @scheduledMonth)
                        AND (@status IS NULL OR a.status = @status)
                        AND (@fromDate::timestamp IS NULL OR a.actual_audit_date >= @fromDate::timestamp)
                        AND (@toDate::timestamp IS NULL OR a.actual_audit_date <= @toDate::timestamp)
                        AND (@search IS NULL OR sm.society_name ILIKE '%' || @search || '%')";

                string countSql = $@"
                    SELECT COUNT(DISTINCT a.calendar_id)
                    FROM audit_calendar a
                    INNER JOIN society_master sm ON a.society_id = sm.society_id
                    LEFT JOIN type_of_society t ON sm.type_of_society_id = t.type_id
                    LEFT JOIN block_master b ON sm.block_id = b.block_code
                    {whereClause};";

                string dataSql = $@"
                    SELECT DISTINCT
                        a.calendar_id AS CalendarId,
                        a.society_id AS SocietyId,
                        a.financial_year AS FinancialYear,
                        a.scheduled_month AS ScheduledMonth,
                        a.actual_audit_date AS ActualAuditDate,
                        a.status AS Status,
                        a.assigned_inspector_id AS AssignedInspectorId,
                        sm.society_name AS ProposedSocietyName,
                        sm.type_of_society_id AS TypeOfSocietyId,
                        t.type_name AS SocietyTypeName,
                        sm.block_id AS BlockId,
                        b.name AS BlockName
                    FROM audit_calendar a
                    INNER JOIN society_master sm ON a.society_id = sm.society_id
                    LEFT JOIN type_of_society t ON sm.type_of_society_id = t.type_id
                    LEFT JOIN block_master b ON sm.block_id = b.block_code
                    {whereClause}
                    ORDER BY a.actual_audit_date DESC
                    OFFSET @skip LIMIT @take;";

                string combinedSql = countSql + dataSql;
                
                using (var multi = await _db.QueryMultipleAsync(combinedSql, new
                {
                    societyId, financialYear, scheduledMonth, status, fromDate, toDate, search,
                    skip = (page - 1) * size,
                    take = size
                }))
                {
                    var totalCount = await multi.ReadFirstAsync<int>();
                    var data = await multi.ReadAsync<InspectorAuditCalendar>();
                    
                    return (data, totalCount);
                }
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<IReadOnlyCollection<AuditCalendarDto>> GetApprovedListForInspector(Guid userId, CancellationToken cancellationToken)
        {
            using var connection = _connectionFactory.CreateConnection();
            await OpenConnectionAsync(connection, cancellationToken);

            const string sql = @"
                SELECT 
                    a.calendar_id AS CalendarId,
                    a.society_id AS SocietyId,
                    a.financial_year AS FinancialYear,
                    a.scheduled_month AS ScheduledMonth,
                    a.actual_audit_date AS ActualAuditDate,
                    a.status AS Status,
                    a.assigned_inspector_id AS AssignedInspectorId,
                    a.cross_audit_flag AS CrossAuditFlag,

                    sm.society_name AS ProposedSocietyName,
                    t.type_name AS SocietyTypeName

                FROM audit_calendar a
                INNER JOIN society_master sm ON a.society_id = sm.society_id
                LEFT JOIN type_of_society t ON sm.type_of_society_id = t.type_id

                WHERE a.assigned_inspector_id = @UserId 
                AND a.status = 'AC_APPROVED'
                
                AND NOT EXISTS (
                    SELECT 1 
                    FROM audit_thrift_credit_cooperative_society r 
                    WHERE r.calendar_id = a.calendar_id 
                    AND r.status = 'AR_SUBMITTED'
                )
                
                ORDER BY a.actual_audit_date DESC;";

            var result = await connection.QueryAsync<AuditCalendarDto>(new CommandDefinition(
                sql,
                new { UserId = userId },
                cancellationToken: cancellationToken
            ));

            return result.ToList();
        }

        public async Task<Guid> InsertDraftAsync(AuditCalendarDto dto)
        {
            try
            {
                string sql = @"
                    INSERT INTO audit_calendar 
                    (
                        society_id, 
                        financial_year, 
                        scheduled_month, 
                        actual_audit_date,
                        assigned_inspector_id, 
                        status,
                        approved_by_id,
                        cross_audit_flag
                    )
                    VALUES 
                    (
                        @SocietyId, 
                        @FinancialYear, 
                        @ScheduledMonth, 
                        @ActualAuditDate,
                        @UserId,
                        @ActionCode,
                        @UserId,
                        false
                    )
                    RETURNING calendar_id;
                ";

                return await _db.ExecuteScalarAsync<Guid>(sql, new
                {
                    dto.SocietyId,          
                    dto.FinancialYear,      
                    dto.ActionCode,
                    dto.ActualAuditDate,
                    dto.ScheduledMonth,      
                    dto.UserId
                });
            }
            catch (Exception Ex)
            {
                // Log the error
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
                        society_id = @SocietyId,
                        financial_year = @FinancialYear,
                        scheduled_month = @ScheduledMonth,
                        actual_audit_date = @ActualAuditDate,
                        assigned_inspector_id = @UserId,
                        status = @ActionCode,
                        approved_by_id = @UserId,
                        cross_audit_flag = false
                    WHERE calendar_id = @CalendarId
                ";

                var rowsAffected = await _db.ExecuteAsync(sql, new
                {
                    dto.CalendarId,
                    dto.SocietyId,
                    dto.FinancialYear,
                    dto.ActionCode,
                    dto.ActualAuditDate,
                    dto.ScheduledMonth,
                    dto.UserId
                });

                if (rowsAffected == 0)
                {
                    throw new Exception("Update failed. Calendar ID not found.");
                }
            }
            catch (Exception Ex)
            {
                // Log the error
                throw;
            }
        }



        public async Task UpdateDraftStatusAsync(Guid calendarId, string status, IDbTransaction transaction)
        {
            const string updateAuditCalendarSql = @"
                UPDATE audit_calendar SET status = @Status 
                where calendar_id = @CalendarId;";

                var auditCalendarUpdatedRows = await _db.ExecuteAsync(
                    updateAuditCalendarSql,
                    new
                    {
                        Status = status,
                        CalendarId = calendarId
                    },
                    transaction
                );

                if (auditCalendarUpdatedRows == 0)
                {
                    throw new InvalidOperationException(
                        $"Audit Calendar {calendarId} not found while updating workflow status.");
                }
                transaction.Commit();
        }

        public async Task DeleteAsync(Guid id)
        {
            try
            {

                const string sql = @"
                    DELETE FROM audit_calendar
                    WHERE calendar_id = @id;";
            
                await _db.ExecuteAsync(sql, new { id });
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        // public async Task UpdateDraftAsync(AuditCalendarDto dto)
        // {
        //     try
        //     {
        //         string sql = @"
        //         UPDATE audit_calendar
        //         SET
        //         society_id      = COALESCE(@SocietyId, society_id),
        //         block_id       = COALESCE(@BlockId, block_id),
        //         financial_year  = COALESCE(@FinancialYear, financial_year),
        //         scheduled_month = COALESCE(@FromScheduledMonth, scheduled_month),
        //         inspector_id    = COALESCE(@UserId, inspector_id),
        //         To_scheduled_month = COALESCE(@ToScheduledMonth, To_scheduled_month)
        //         WHERE calendar_id = @CalendarId;
        //         ";
        //         await _db.ExecuteAsync(sql, new
        //         {
        //             dto.SocietyId,
        //             dto.BlockId,
        //             dto.FinancialYear,
        //             dto.FromScheduledMonth,
        //             dto.UserId,
        //             dto.ToScheduledMonth,
        //             dto.CalendarId,
        //         });
        //     }
        //     catch (Exception ex)
        //     {
        //         throw;
        //     }
        // }

        // Function Login to Be Changed UpdateDraftStatusAsync
        // public async Task UpdateDraftStatusAsync(StatusAuditCalendarDto dto)
        // {
        //     try
        //     {
        //         string sql = @"
        //          UPDATE audit_calendar
        //          SET 
        //              status = CASE 
        //                          WHEN status = 'DRAFT' THEN @Status
        //                          ELSE status
        //                       END,
        //              srauditor_id = CASE 
        //                                WHEN status = 'DRAFT' THEN @UserId
        //                                ELSE srauditor_id
        //                             END,
        //              srauditor_audit_date = CASE 
        //                                        WHEN status = 'DRAFT' THEN NOW()
        //                                        ELSE srauditor_audit_date
        //                                     END,
        //              statusbyauditofficer = CASE 
        //                                         WHEN status <> 'DRAFT' THEN @Status
        //                                         ELSE statusbyauditofficer
        //                                     END,
        //              auditofficer = CASE 
        //                                WHEN status <> 'DRAFT' THEN @UserId
        //                                ELSE auditofficer
        //                             END,
        //              auditofficer_audit_date = CASE 
        //                                            WHEN status <> 'DRAFT' THEN NOW()
        //                                            ELSE auditofficer_audit_date
        //                                         END
        //          WHERE calendar_id = @CalendarId;
        //     ";

        //         await _db.ExecuteAsync(sql, new
        //         {
        //             CalendarId = dto.CalendarId,
        //             Status = dto.Status,
        //             UserId = dto.UserId,
        //         });
        //     }
        //     catch (Exception ex)
        //     {
        //         throw;
        //     }
        // }

        // Function Login to Be Changed UpdateReportTypeAsync
        // public async Task UpdateReportTypeAsync(ReportAuditCalendarDto dto)
        // {
        //     try
        //     {
        //         string sql = @"
        //          UPDATE audit_calendar
        //          SET 
        //             report_type = @Status
        //          WHERE calendar_id = @CalendarId;
        //     ";

        //         await _db.ExecuteAsync(sql, new
        //         {
        //             CalendarId = dto.CalendarId,
        //             Status = dto.ReportType,
        //             UserId = dto.UserId,
        //         });
        //     }
        //     catch (Exception ex)
        //     {
        //         throw;
        //     }
        // }

        public async Task<CalendarStatus> GetStatusAsync(Guid calendarId)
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

        public async Task<Guid> GetSocietyIdByCalendarIdAsync(Guid calendarId)
        {
            try
            {
                string sql = "SELECT society_id FROM audit_calendar WHERE calendar_id = @calendarId";
                return await _db.ExecuteScalarAsync<Guid>(sql, new { calendarId });
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<bool> CheckForBlockId(Guid userId, Guid societyId)
        {
            try
            {
                string sql = @"
                    SELECT EXISTS (
                        SELECT 1
                        FROM society_master sm
                        JOIN users usr ON sm.block_id = usr.block::integer
                        WHERE sm.society_id = @SocietyId 
                        AND usr.id = @UserId
                    );
                ";

                return await _db.ExecuteScalarAsync<bool>(sql, new { SocietyId = societyId, UserId = userId });
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<bool> CheckForSocietyId(Guid societyId)
        {
            try
            {
                string sql = @"
                    SELECT EXISTS (
                        SELECT 1
                        FROM audit_calendar ac
                        WHERE ac.society_id = @SocietyId 
                    );
                ";

                return await _db.ExecuteScalarAsync<bool>(sql, new { SocietyId = societyId });
            }
            catch (Exception ex)
            {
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


    }
}
