using Dapper;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using System.Data;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class AuditReportRepository : IAuditReportRepository
    {
        private readonly IDbConnection _db;

        public AuditReportRepository(IDbConnection db)
        {
            _db = db;
        }

        public async Task<long> CreateAsync(AuditReport report)
        {
            try
            {
                var sql = @"
                INSERT INTO audit_reports
                (calendar_id, report_type, normal_audit_type, special_audit_type,
                report_content_structured, report_content_free_text,
                status, created_by)
                VALUES
                (@CalendarId, @ReportType, @NormalAuditType, @SpecialAuditType,
                CAST(@ReportContentStructured AS JSONB),
                @ReportContentFreeText, @Status, @CreatedBy)
                RETURNING report_id;      
                ";

                return await _db.ExecuteScalarAsync<long>(sql, report);
            }
            catch (Exception ex)
            {
                throw new Exception("Error creating audit report", ex);
            }

        }

        public async Task InsertParasAsync(long reportId, List<AuditPara> paras)
        {
            try
            {
                var sql = @"
                INSERT INTO audit_paras
                (report_id, para_number, para_description, amount_involved)
                VALUES (@ReportId, @ParaNumber, @ParaDescription, @AmountInvolved);
                ";

                foreach (var para in paras)
                {
                    para.ReportId = reportId;
                    await _db.ExecuteAsync(sql, para);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error inserting audit paras", ex);
            }

        }

        public async Task UpdateStatusAsync(long reportId, string status)
        {
            try
            {
                await _db.ExecuteAsync(
                "UPDATE audit_reports SET status=@status WHERE report_id=@reportId",
                new { reportId, status }
            );
            }
            catch (Exception ex)
            {
                throw new Exception("Error updating audit report status", ex);
            }
        }
        public async Task ApprovedStatusAsync(long reportId, string status)
        {
            try
            {
                await _db.ExecuteAsync(
                "UPDATE audit_reports SET status=@status WHERE report_id=@reportId",
                new { reportId, status }
            );
            }
            catch (Exception ex)
            {
                throw new Exception("Error updating audit report status", ex);
            }
        }
        public async Task<AuditReport?> GetByIdAsync(long reportId)
        {
            try
            {
                return await _db.QueryFirstOrDefaultAsync<AuditReport>(
                "SELECT * FROM audit_reports WHERE report_id = @reportId",
                new { reportId }
            );
            }
            catch(Exception ex)
            {
                throw new Exception("Error while get the Audit_Report", ex);
            }
        }

        public async Task UpdateAsync(AuditReport report)
        {
            try
            {
                var sql = @"
                UPDATE audit_reports
                SET report_type=@ReportType,
                    normal_audit_type=@NormalAuditType,
                    special_audit_type=@SpecialAuditType,
                    report_content_structured=CAST(@ReportContentStructured AS JSONB),
                    report_content_free_text=@ReportContentFreeText
                WHERE report_id=@ReportId;
            ";
                await _db.ExecuteAsync(sql, report);
            }
            catch( Exception ex )
            {
                throw new Exception("Error while updating Audit_Report", ex);
            }            
        }

        public async Task DeleteParasByReportIdAsync(long reportId, bool Status)
        {
            try
            {
                await _db.ExecuteAsync(
               // "DELETE FROM audit_paras WHERE report_id=@reportId",
               "UPDATE audit_paras set status = @Status WHERE report_id=@reportId",
                new { reportId }
            );
            }
            catch (Exception ex)
            {
                throw new Exception("Error deleting audit paras", ex);
            }
        }

        public async Task DeleteAsync(long reportId, bool Status)
        {
            try
            {
                await _db.ExecuteAsync(
                // "DELETE FROM audit_paras WHERE report_id=@reportId",
                "UPDATE audit_reports set isactive = @Status WHERE report_id=@reportId",
                new { reportId }
            );
            }
            catch (Exception ex)
            {
                throw new Exception("Error deleting audit paras", ex);
            }
        }

        public async Task<IEnumerable<AuditReport>> GetAuditReportList(long? reportId, string? Active, int page, int size)
        {
            string sql = @"
            SELECT 
            ar.report_id AS ReportId,
            ar.calendar_id AS CalendarId,
            ar.report_type AS ReportType,
            ar.normal_audit_type AS NormalAuditType,
            ar.special_audit_type AS SpecialAuditType,
            ar.report_content_structured AS ReportContentStructured,
            ar.report_content_free_text AS ReportContentFreeText,
            ar.status AS Status,
            ar.created_by AS CreatedBy,
            ar.created_on AS CreatedOn,
            ap.report_id AS ParaReportId,
            ap.para_number AS ParaNumber,
            ap.para_description AS ParaDescription,
            ap.amount_involved AS AmountInvolved
            FROM audit_reports ar
            LEFT JOIN audit_paras ap ON ar.report_id = ap.report_id
            WHERE (@reportId = 0 OR ar.report_id = @reportId)
            and
            (@Active is NULL or @Active = '' or ar.status = @Active)
            ORDER BY ar.created_on DESC
            LIMIT @take OFFSET @skip;
            ";

            var lookup = new Dictionary<long, AuditReport>();

            var result = await _db.QueryAsync<AuditReport, AuditPara, AuditReport>(
                sql,
                (report, para) =>
                {
                    if (!lookup.TryGetValue(report.ReportId, out var auditReport))
                    {
                        auditReport = report;
                        auditReport.Paras = new List<AuditPara>();
                        lookup.Add(auditReport.ReportId, auditReport);
                    }

                    if (para != null && para.ParaNumber != 0)
                    {
                        auditReport.Paras.Add(new AuditPara
                        {
                            ReportId = auditReport.ReportId,
                            ParaNumber = para.ParaNumber,
                            ParaDescription = para.ParaDescription,
                            AmountInvolved = para.AmountInvolved
                        });
                    }

                    return auditReport;
                },
                new
                {
                    reportId = reportId ?? 0,
                    Active = string.IsNullOrWhiteSpace(Active) ? null : Active,
                    skip = (page - 1) * size,
                    take = size
                },
                splitOn: "ParaNumber"
            );

            return lookup.Values;
        }

        public async Task<AuditPara?> GetParaByIdAsync(long paraId)
        {
            try
            {
                return await _db.QueryFirstOrDefaultAsync<AuditPara>(
                    @"SELECT para_id AS ParaId, report_id AS ReportId, para_number AS ParaNumber, 
                             para_description AS ParaDescription, amount_involved AS AmountInvolved, 
                             para_status AS ParaStatus, society_reply_text AS SocietyReplyText, 
                             society_evidence_path AS SocietyEvidencePath, 
                             meeting_proceedings_path AS MeetingProceedingsPath, 
                             removed_by_user_id AS RemovedByUserID, removed_at AS RemovedAt
                      FROM audit_paras WHERE para_id = @paraId",
                    new { paraId }
                );
            }
            catch (Exception ex)
            {
                throw new Exception("Error getting audit para by id", ex);
            }
        }

        public async Task UpdateParaAsync(AuditPara para)
        {
            try
            {
                var sql = @"
                UPDATE audit_paras
                SET society_reply_text = @SocietyReplyText,
                    society_evidence_path = @SocietyEvidencePath,
                    meeting_proceedings_path = @MeetingProceedingsPath,
                    para_status = @ParaStatus,
                    removed_by_user_id = @RemovedByUserID,
                    removed_at = @RemovedAt
                WHERE para_id = @ParaId;
                ";
                await _db.ExecuteAsync(sql, para);
            }
            catch (Exception ex)
            {
                throw new Exception("Error updating audit para", ex);
            }
        }

        public async Task UpdateParaStatusAsync(long paraId, string status, Guid? userId = null)
        {
            try
            {
                var sql = @"
                UPDATE audit_paras
                SET para_status = @status" + (userId.HasValue ? ", removed_by_user_id = @userId, removed_at = NOW()" : "") + @"
                WHERE para_id = @paraId;
                ";
                await _db.ExecuteAsync(sql, new { paraId, status, userId });
            }
            catch (Exception ex)
            {
                throw new Exception("Error updating audit para status", ex);
            }
        }
    }
}