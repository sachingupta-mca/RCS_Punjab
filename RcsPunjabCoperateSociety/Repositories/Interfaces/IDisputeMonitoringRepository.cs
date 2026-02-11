using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IDisputeMonitoringRepository
    {
        Task<PaginatedResult<DisputeMonitoringInboxItemDto>> GetInboxCasesAsync(
            List<string>? courtLevels, 
            string? status, 
            int page,
            int pageSize,
            string? searchTerm,
            CancellationToken cancellationToken);

        Task<IReadOnlyCollection<DisputeCauselistItemDto>> GetCauselistAsync(
            List<string>? courtLevels, 
            DateTime date, 
            CancellationToken cancellationToken);

        Task<DisputeDashboardStatisticsDto> GetStatisticsAsync(
            List<string>? courtLevels, 
            CancellationToken cancellationToken);

        Task<IReadOnlyCollection<DisputeOverwatchCourtDto>> GetSubordinateCourtMetricsAsync(
            List<string>? courtLevels, 
            CancellationToken cancellationToken);

        Task<PublicCaseTrackingDto?> GetPublicCaseDetailsAsync(
            string caseNumber, 
            CancellationToken cancellationToken);

        Task<DisputeHearingDto> CreateHearingAsync(
            CreateHearingDto hearing, 
            CancellationToken cancellationToken);

        Task<DisputeHearingDto> UpdateHearingAsync(
            UpdateHearingDto hearing, 
            CancellationToken cancellationToken);


        Task<List<string>?> GetUserCourtLevelsAsync(
            Guid userId, 
            CancellationToken cancellationToken);
    }
}
