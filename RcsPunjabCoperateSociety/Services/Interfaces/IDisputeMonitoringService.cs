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

        Task<IReadOnlyCollection<DisputeCauselistItemDto>> GetUpcomingHearingsAsync(
            Guid user, 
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

        /// <summary>
        /// Generate summons for a scheduled hearing
        /// </summary>
        Task<bool> GenerateSummonsAsync(
            Guid caseId, 
            Guid hearingId, 
            CancellationToken cancellationToken);

        Task<DisputeHearingDto?> GetHearingByIdAsync(
            Guid hearingId,
            CancellationToken cancellationToken);

        Task<List<DisputeHearingDto>> GetHearingsByCaseIdAsync(
            Guid caseId, 
            CancellationToken cancellationToken);

        // Hearing conduct operations
        Task<bool> UpdateAttendanceAsync(
            Guid hearingId,
            UpdateAttendanceDto dto,
            Guid userId,
            CancellationToken cancellationToken);

        Task<bool> UpdateProceedingsAsync(
            Guid hearingId,
            UpdateProceedingsDto dto,
            Guid userId,
            CancellationToken cancellationToken);

        Task<bool> SetNextHearingDateAsync(
            Guid hearingId,
            SetNextHearingDto dto,
            Guid userId,
            CancellationToken cancellationToken);

        Task<bool> ProceedExParteAsync(
            Guid hearingId,
            Guid userId,
            CancellationToken cancellationToken);

        Task<bool> SubmitFinalOrderWithFileAsync(
            Guid hearingId,
            FinalOrderSubmissionDto dto,
            Guid userId,
            CancellationToken cancellationToken);

        /// <summary>
        /// Get complete case details with all related information
        /// </summary>
        Task<DisputeCaseDetailsResponseDto?> GetCaseDetailsAsync(
            Guid caseId,
            Guid userId,
            CancellationToken cancellationToken);
    }
}
