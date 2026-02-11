using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class DisputeMonitoringRepository : IDisputeMonitoringRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ILogger<DisputeMonitoringRepository> _logger;

        public DisputeMonitoringRepository(
            IDbConnectionFactory connectionFactory,
            ILogger<DisputeMonitoringRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        public async Task<IReadOnlyCollection<DisputeMonitoringInboxItemDto>> GetInboxCasesAsync(
            List<string>? courtLevels,
            string? status,
            CancellationToken cancellationToken)
        {
            var sql = @"
                SELECT 
                    case_id as CaseId,
                    case_number as CaseNumber,
                    subject as Subject,
                    petitioner_details->>'name' as PetitionerName,
                    respondent_details->>'name' as RespondentName,
                    filing_date as FilingDate,
                    status as Status,
                    court_level as CourtLevel
                FROM disputes_cases
                WHERE (@CourtLevels IS NULL OR court_level = ANY(@CourtLevels))
                  AND (@Status IS NULL OR status = @Status)
                ORDER BY filing_date DESC";

            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QueryAsync<DisputeMonitoringInboxItemDto>(
                new CommandDefinition(sql, new { CourtLevels = courtLevels?.ToArray(), Status = status }, cancellationToken: cancellationToken));
            
            return result.ToList();
        }

        public async Task<IReadOnlyCollection<DisputeCauselistItemDto>> GetCauselistAsync(
            List<string>? courtLevels,
            DateTime date,
            CancellationToken cancellationToken)
        {
            var sql = @"
                SELECT 
                    dc.case_id as CaseId,
                    dc.case_number as CaseNumber,
                    dc.subject as Subject,
                    dh.hearing_date as HearingDate,
                    dh.hearing_time as HearingTime,
                    dc.petitioner_details->>'name' as PetitionerName,
                    dc.respondent_details->>'name' as RespondentName,
                    dh.status as Status
                FROM disputes_cases dc
                INNER JOIN dispute_hearings dh ON dc.case_id = dh.case_id
                WHERE (@CourtLevels IS NULL OR dc.court_level = ANY(@CourtLevels))
                  AND dh.hearing_date = @Date
                  AND dh.status IN ('SCHEDULED', 'CONDUCTED')
                ORDER BY dh.hearing_time, dc.case_number";

            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QueryAsync<DisputeCauselistItemDto>(
                new CommandDefinition(sql, new { CourtLevels = courtLevels?.ToArray(), Date = date.Date }, cancellationToken: cancellationToken));
            
            return result.ToList();
        }

        public async Task<DisputeDashboardStatisticsDto> GetStatisticsAsync(
            List<string>? courtLevels,
            CancellationToken cancellationToken)
        {
            var sql = @"
                SELECT 
                    COUNT(*) FILTER (WHERE status IN ('FILED', 'HEARING')) as TotalPending,
                    COUNT(*) FILTER (WHERE status = 'DISPOSED') as TotalDisposed,
                    COUNT(*) FILTER (WHERE status = 'FILED') as TotalFiled,
                    (
                        SELECT COUNT(DISTINCT dh.case_id)
                        FROM dispute_hearings dh
                        INNER JOIN disputes_cases dc ON dc.case_id = dh.case_id
                        WHERE (@CourtLevels IS NULL OR dc.court_level = ANY(@CourtLevels))
                          AND dh.hearing_date = CURRENT_DATE
                          AND dh.status IN ('SCHEDULED', 'CONDUCTED')
                    ) as TodaysHearings
                FROM disputes_cases
                WHERE (@CourtLevels IS NULL OR court_level = ANY(@CourtLevels))
                  AND status != 'DELETED'";

            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QuerySingleAsync<DisputeDashboardStatisticsDto>(
                new CommandDefinition(sql, new { CourtLevels = courtLevels?.ToArray() }, cancellationToken: cancellationToken));
            
            result.CourtLevel = courtLevels == null ? "ALL" : string.Join(", ", courtLevels);
            return result;
        }

        public async Task<IReadOnlyCollection<DisputeOverwatchCourtDto>> GetSubordinateCourtMetricsAsync(
            List<string>? courtLevels,
            CancellationToken cancellationToken)
        {
            // If NULL (superadmin), show all courts
            // If list provided, show those specific courts
            var sql = @"
                SELECT 
                    court_level as CourtLevel,
                    court_level as CourtName,
                    COUNT(*) FILTER (WHERE status IN ('FILED', 'HEARING')) as PendingCases,
                    COUNT(*) FILTER (WHERE status = 'DISPOSED') as DisposedCases,
                    COUNT(*) FILTER (WHERE status = 'FILED' AND filing_date >= CURRENT_DATE - INTERVAL '30 days') as NewFilings
                FROM disputes_cases
                WHERE (@CourtLevels IS NULL OR court_level = ANY(@CourtLevels))
                  AND status != 'DELETED'
                GROUP BY court_level
                ORDER BY court_level";

            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QueryAsync<DisputeOverwatchCourtDto>(
                new CommandDefinition(sql, new { CourtLevels = courtLevels?.ToArray() }, cancellationToken: cancellationToken));
            
            return result.ToList();
        }

        public async Task<PublicCaseTrackingDto?> GetPublicCaseDetailsAsync(
            string caseNumber,
            CancellationToken cancellationToken)
        {
            // Get case basic details
            var caseSql = @"
                SELECT 
                    case_number as CaseNumber,
                    status as Status,
                    subject as Subject,
                    petitioner_details->>'name' as PetitionerName,
                    respondent_details->>'name' as RespondentName,
                    filing_date as FilingDate,
                    final_order_path as FinalOrderPath,
                    case_id as CaseId
                FROM disputes_cases
                WHERE case_number = @CaseNumber
                  AND status != 'DELETED'";

            using var connection = _connectionFactory.CreateConnection();
            var caseDetails = await connection.QuerySingleOrDefaultAsync<dynamic>(
                new CommandDefinition(caseSql, new { CaseNumber = caseNumber }, cancellationToken: cancellationToken));

            if (caseDetails == null)
            {
                return null;
            }

            // Get hearings (public proceedings only, no internal notes)
            var hearingsSql = @"
                SELECT 
                    hearing_date as HearingDate,
                    proceedings as Proceedings,
                    next_hearing_date as NextHearingDate
                FROM dispute_hearings
                WHERE case_id = @CaseId
                  AND status = 'CONDUCTED'
                  AND proceedings IS NOT NULL
                ORDER BY hearing_date DESC";

            var hearings = await connection.QueryAsync<HearingRecordDto>(
                new CommandDefinition(hearingsSql, new { CaseId = (Guid)caseDetails.CaseId }, cancellationToken: cancellationToken));

            // Get next hearing date
            var nextHearingSql = @"
                SELECT next_hearing_date
                FROM dispute_hearings
                WHERE case_id = @CaseId
                  AND status = 'SCHEDULED'
                  AND hearing_date >= CURRENT_DATE
                ORDER BY hearing_date
                LIMIT 1";

            var nextHearingDate = await connection.QuerySingleOrDefaultAsync<DateTime?>(
                new CommandDefinition(nextHearingSql, new { CaseId = (Guid)caseDetails.CaseId }, cancellationToken: cancellationToken));

            return new PublicCaseTrackingDto
            {
                CaseNumber = caseDetails.CaseNumber,
                Status = caseDetails.Status,
                Subject = caseDetails.Subject ?? string.Empty,
                PetitionerName = caseDetails.PetitionerName ?? string.Empty,
                RespondentName = caseDetails.RespondentName ?? string.Empty,
                FilingDate = caseDetails.FilingDate,
                NextHearingDate = nextHearingDate,
                Hearings = hearings.ToList(),
                FinalOrderPath = caseDetails.FinalOrderPath
            };
        }

        public async Task<List<string>?> GetUserCourtLevelsAsync(
            Guid userId, 
            CancellationToken cancellationToken)
        {
            try
            {
                const string sql = @"
                    SELECT DISTINCT p.permission_key
                    FROM user_roles ur
                    JOIN role_permissions rp ON rp.role_id = ur.role_id
                    JOIN permissions p ON p.id = rp.permission_id
                    WHERE ur.user_id = @UserId
                      AND p.permission_key LIKE 'dispute:access:court_%'";

                using var connection = _connectionFactory.CreateConnection();
                var permissions = await connection.QueryAsync<string>(
                    new CommandDefinition(sql, new { UserId = userId }, cancellationToken: cancellationToken));

                var permissionsList = permissions.ToList();

                // If no court-level permissions found, user is superadmin (sees ALL)
                if (permissionsList.Count == 0)
                {
                    _logger.LogInformation($"User {userId} has no court level restrictions. Granting access to all cases (superadmin).");
                    return null; // NULL = see all cases
                }

                // Map permissions to court levels
                var courtLevels = new List<string>();
                
                foreach (var permission in permissionsList)
                {
                    // Extract court level from permission key: dispute:access:court_ar -> AR
                    var courtLevel = permission.Replace("dispute:access:court_", "").ToUpper();
                    if (!string.IsNullOrEmpty(courtLevel))
                    {
                        courtLevels.Add(courtLevel);
                    }
                }

                if (courtLevels.Count == 0)
                {
                    _logger.LogWarning($"User {userId} has court permissions but no valid court levels extracted. Denying access.");
                    return new List<string>(); // Empty list = no access
                }

                _logger.LogInformation($"User {userId} has access to court levels: {string.Join(", ", courtLevels)}");
                return courtLevels;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving court levels from user role permissions. Denying access.");
                return new List<string>(); // Empty list = no access
            }
        }
    }
}
