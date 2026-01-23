using Dapper;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using System.Data;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class AuditReportVerificationRepository: IAuditReportVerificationRepository
    {
        private readonly IDbConnection _db;
        public AuditReportVerificationRepository(IDbConnection db)
        {
            _db = db;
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

        public async Task<IEnumerable<AuditReport>> GetAuditReportSrAuditor(long? reportId, string? Active, int page, int size)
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
                  
                     CASE 
                         WHEN ar.status = 'DRFT'
                              AND ar.report_type IN ('NORMAL', 'SPECIAL')
                         THEN 0
                         ELSE 1
                     END AS ActionFlag,
                 
                     ap.report_id AS ParaReportId,
                     ap.para_number AS ParaNumber,
                     ap.para_description AS ParaDescription,               
                     ap.amount_involved AS AmountInvolved
                 FROM audit_reports ar
                 LEFT JOIN audit_paras ap ON ar.report_id = ap.report_id
                 WHERE (@reportId = 0 OR ar.report_id = @reportId)
                 AND (@Active IS NULL OR @Active = '' OR ar.status = @Active)
                 AND (
                     CASE 
                         WHEN @ReportType IS NULL OR @ReportType = ''
                             THEN ar.report_type IN ('NORMAL', 'SPECIAL')
                         ELSE ar.report_type = @ReportType
                     END
                 )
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

        public async Task<IEnumerable<AuditReport>> GetReportAuditOfficer(long? reportId, string? Active, int page, int size)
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
               CASE 
                    WHEN ar.status = 'DRFT'
                         AND ar.report_type IN ('NORMAL', 'APEX')
                    THEN 0
                 WHEN ar.status = 'PENDING'
                         AND ar.report_type = 'SPECIAL'
                    THEN 0
                    ELSE 1
                END AS ActionFlag,
            ap.report_id AS ParaReportId,
            ap.para_number AS ParaNumber,
            ap.para_description AS ParaDescription,
            ap.amount_involved AS AmountInvolved
            FROM audit_reports ar
            LEFT JOIN audit_paras ap ON ar.report_id = ap.report_id
            WHERE (@reportId = 0 OR ar.report_id = @reportId)
            and
            (@Active is NULL or @Active = '' or ar.status = @Active)
            AND (
                @ReportType IS NULL
                OR @ReportType = ''
                OR ar.report_type = @ReportType
            )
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

        public async Task<IEnumerable<AuditReport>> GetAuditReportChiefAuditor(long? reportId, string? Active, int page, int size)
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
                CASE 
                    WHEN ar.status = 'DRFT'
                         AND ar.report_type IN ('NORMAL')
                    THEN 0
                    ELSE 1
                END AS ActionFlag,
            ap.report_id AS ParaReportId,
            ap.para_number AS ParaNumber,
            ap.para_description AS ParaDescription,
            ap.amount_involved AS AmountInvolved
            FROM audit_reports ar
            LEFT JOIN audit_paras ap ON ar.report_id = ap.report_id
            WHERE (@reportId = 0 OR ar.report_id = @reportId)
            and
            (@Active is NULL or @Active = '' or ar.status = @Active)
            AND (
                CASE 
                    WHEN @ReportType IS NULL OR @ReportType = ''
                        THEN ar.report_type IN ('APEX')
                    ELSE ar.report_type = @ReportType
                END
            )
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
    }
}
