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

        public async Task<IReadOnlyCollection<DisputeMonitoringInboxItemDto>> GetInboxAsync(
            Guid userId,
            string? status,
            CancellationToken cancellationToken)
        {
            var courtLevels = await _monitoringRepository.GetUserCourtLevelsAsync(userId, cancellationToken);
            return await _monitoringRepository.GetInboxCasesAsync(courtLevels, status, cancellationToken);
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
            var hearing = new DisputeHearing
            {
                HearingId = Guid.NewGuid(),
                CaseId = request.CaseId,
                HearingDate = request.HearingDate,
                HearingTime = request.HearingTime,
                InternalNotes = request.InternalNotes,
                Status = "SCHEDULED",
                CreatedBy = userId,
                CreatedOn = DateTime.UtcNow,
                UpdatedBy = userId
            };

            var created = await _hearingRepository.CreateHearingAsync(hearing, cancellationToken);
            return _mapper.Map<DisputeHearingDto>(created);
        }

        public async Task<DisputeHearingDto> UpdateHearingAsync(
            UpdateHearingDto request,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var existing = await _hearingRepository.GetHearingByIdAsync(request.HearingId, cancellationToken);
            if (existing == null)
            {
                throw new KeyNotFoundException($"Hearing {request.HearingId} not found");
            }

            existing.Proceedings = request.Proceedings ?? existing.Proceedings;
            existing.InternalNotes = request.InternalNotes ?? existing.InternalNotes;
            existing.NextHearingDate = request.NextHearingDate ?? existing.NextHearingDate;
            existing.Status = request.Status;
            existing.UpdatedBy = userId;
            existing.UpdatedOn = DateTime.UtcNow;
            existing.ConductedBy = userId;

            var updated = await _hearingRepository.UpdateHearingAsync(existing, cancellationToken);
            return _mapper.Map<DisputeHearingDto>(updated);
        }
    }
}
