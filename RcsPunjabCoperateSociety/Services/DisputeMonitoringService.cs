using System.Security.Claims;
using AutoMapper;
using Dapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;


namespace RcsPunjabCoperateSociety.Services
{
    public class DisputeMonitoringService : IDisputeMonitoringService
    {
        private readonly IDisputeMonitoringRepository _monitoringRepository;
        private readonly IDisputeHearingRepository _hearingRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<DisputeMonitoringService> _logger;

        public DisputeMonitoringService(IDisputeMonitoringRepository monitoringRepository,
            IDisputeHearingRepository hearingRepository,
            IMapper mapper,
            ILogger<DisputeMonitoringService> logger)
        {
            _monitoringRepository = monitoringRepository;
            _hearingRepository = hearingRepository;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<PaginatedResult<DisputeMonitoringInboxItemDto>> GetInboxAsync(
            Guid userId,
            string? status,
            int page,
            int pageSize,
            string? searchTerm,
            CancellationToken cancellationToken)
        {
            var courtLevels = await _monitoringRepository.GetUserCourtLevelsAsync(userId, cancellationToken);
            return await _monitoringRepository.GetInboxCasesAsync(courtLevels, status, page, pageSize, searchTerm, cancellationToken);
        }

        public async Task<IReadOnlyCollection<DisputeCauselistItemDto>> GetCauselistAsync(
            Guid userId,
            DateTime? date,
            CancellationToken cancellationToken)
        {
            var courtLevels = await _monitoringRepository.GetUserCourtLevelsAsync(userId, cancellationToken);
            var targetDate = date ?? DateTime.Today;
            
            return await _monitoringRepository.GetCauselistAsync(courtLevels, targetDate, cancellationToken);
        }

        public async Task<DisputeDashboardStatisticsDto> GetStatisticsAsync(
            Guid userId,
            CancellationToken cancellationToken)
        {
            var courtLevels = await _monitoringRepository.GetUserCourtLevelsAsync(userId, cancellationToken);
            return await _monitoringRepository.GetStatisticsAsync(courtLevels, cancellationToken);
        }

        public async Task<IReadOnlyCollection<DisputeOverwatchCourtDto>> GetOverwatchDashboardAsync(
            Guid user,
            CancellationToken cancellationToken)
        {
            var courtLevels = await _monitoringRepository.GetUserCourtLevelsAsync(user, cancellationToken);
            
            if (courtLevels != null && courtLevels.Count <= 1)
            {
                _logger.LogWarning($"User with single court level attempted to access overwatch dashboard");
                return Array.Empty<DisputeOverwatchCourtDto>();
            }
            
            return await _monitoringRepository.GetSubordinateCourtMetricsAsync(courtLevels, cancellationToken);
        }

        public async Task<PublicCaseTrackingDto?> TrackCasePublicAsync(
            string caseNumber,
            CancellationToken cancellationToken)
        {
            return await _monitoringRepository.GetPublicCaseDetailsAsync(caseNumber, cancellationToken);
        }

        public async Task<DisputeHearingDto> CreateHearingAsync(
            CreateHearingDto request,
            Guid userId,
            CancellationToken cancellationToken)
        {
            // Set the CreatedBy field in the DTO
            request.CreatedBy = userId;
            
            // Use the monitoring repository which handles the full hearing creation including court details
            return await _monitoringRepository.CreateHearingAsync(request, cancellationToken);
        }

        public async Task<DisputeHearingDto> UpdateHearingAsync(
            UpdateHearingDto request,
            Guid userId,
            CancellationToken cancellationToken)
        {
            // Verify hearing exists? 
            // The repository update will return null or throw if not found depending on implementation.
            // But DisputeMonitoringRepository.UpdateHearingAsync uses UPDATE RETURNING *, so it might return null if no row updated.
            // Actually my implementation of UpdateHearingAsync in DisputeMonitoringRepository uses QuerySingleAsync, so it will throw if not found.
            
            // We can just forward the request
            return await _monitoringRepository.UpdateHearingAsync(request, cancellationToken);
        }
    }
}
