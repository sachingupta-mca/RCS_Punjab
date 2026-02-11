using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IDisputeMonitoringService
    {
        /// <summary>
        /// Get inbox cases for the current user's court level
        /// </summary>
            Task<PaginatedResult<DisputeMonitoringInboxItemDto>> GetInboxAsync(
            Guid user, 
            string? status,
            int page,
            int pageSize,
            string? searchTerm, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Get causelist for the current user's court level
        /// </summary>
        Task<IReadOnlyCollection<DisputeCauselistItemDto>> GetCauselistAsync(
            Guid user, 
            DateTime? date, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Get dashboard statistics for the current user's court level
        /// </summary>
        Task<DisputeDashboardStatisticsDto> GetStatisticsAsync(
            Guid user, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Get overwatch dashboard for DR/JR users to monitor subordinate courts
        /// </summary>
        Task<IReadOnlyCollection<DisputeOverwatchCourtDto>> GetOverwatchDashboardAsync(
            Guid user, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Public tracking - no authentication required
        /// </summary>
        Task<PublicCaseTrackingDto?> TrackCasePublicAsync(
            string caseNumber, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Create a new hearing
        /// </summary>
        Task<DisputeHearingDto> CreateHearingAsync(
            CreateHearingDto request, 
            Guid userId, 
            CancellationToken cancellationToken);

        /// <summary>
        /// Update hearing proceedings
        /// </summary>
        Task<DisputeHearingDto> UpdateHearingAsync(
            UpdateHearingDto request, 
            Guid userId, 
            CancellationToken cancellationToken);
    }
}
