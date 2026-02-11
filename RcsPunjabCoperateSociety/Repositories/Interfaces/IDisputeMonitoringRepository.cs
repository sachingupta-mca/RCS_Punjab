using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IDisputeMonitoringRepository
    {
        /// <summary>
        /// Get inbox cases (FILED status) for court levels
        /// NULL courtLevels = superadmin (sees all)
        /// </summary>
        Task<IReadOnlyCollection<DisputeMonitoringInboxItemDto>> GetInboxCasesAsync(
            List<string>? courtLevels, 
            string? status, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Get causelist for court levels and date
        /// NULL courtLevels = superadmin (sees all)
        /// </summary>
        Task<IReadOnlyCollection<DisputeCauselistItemDto>> GetCauselistAsync(
            List<string>? courtLevels, 
            DateTime date, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Get dashboard statistics for court levels
        /// NULL courtLevels = superadmin (sees all)
        /// </summary>
        Task<DisputeDashboardStatisticsDto> GetStatisticsAsync(
            List<string>? courtLevels, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Get metrics for subordinate courts (for overwatch)
        /// NULL courtLevels = superadmin (sees all courts)
        /// </summary>
        Task<IReadOnlyCollection<DisputeOverwatchCourtDto>> GetSubordinateCourtMetricsAsync(
            List<string>? courtLevels, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Get public case details by case number (no sensitive data)
        /// </summary>
        Task<PublicCaseTrackingDto?> GetPublicCaseDetailsAsync(
            string caseNumber, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Get user's court level permissions through their roles
        /// Returns NULL for superadmin (no restrictions), empty list for no access, or list of court levels (AR, JR, DR)
        /// </summary>
        Task<List<string>?> GetUserCourtLevelsAsync(
            Guid userId, 
            CancellationToken cancellationToken);
    }
}
