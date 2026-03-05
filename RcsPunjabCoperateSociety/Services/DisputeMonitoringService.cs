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

        public async Task<IReadOnlyCollection<DisputeCauselistItemDto>> GetUpcomingHearingsAsync(
            Guid userId,
            CancellationToken cancellationToken)
        {
            var courtLevels = await _monitoringRepository.GetUserCourtLevelsAsync(userId, cancellationToken);
            return await _monitoringRepository.GetUpcomingHearingsAsync(courtLevels, cancellationToken);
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
            
            // Update the current hearing
            var updatedHearing = await _monitoringRepository.UpdateHearingAsync(request, cancellationToken);
            
            // If NextHearingDate is provided, create a new hearing record
            if (request.NextHearingDate.HasValue)
            {
                 var newHearing = new CreateHearingDto
                 {
                     CaseId = updatedHearing.CaseId,
                     HearingDate = request.NextHearingDate.Value,
                     HearingTime = request.NextHearingTime ?? "10:00",
                     CreatedBy = userId
                 };
                 
                 await _monitoringRepository.CreateHearingAsync(newHearing, cancellationToken);
            }

            return updatedHearing;
        }

        public async Task<bool> GenerateSummonsAsync(Guid caseId, Guid hearingId, CancellationToken cancellationToken)
        {
            // STUB: Real implementation would generate PDF and email/SMS parties
            // For now, we just log and return true
            _logger.LogInformation($"Generating summons for Case {caseId}, Hearing {hearingId}");
            await Task.Delay(100, cancellationToken); // Simulate work
            return true;
        }

        public async Task<DisputeHearingDto?> GetHearingByIdAsync(
            Guid hearingId,
            CancellationToken cancellationToken)
        {
            return await _monitoringRepository.GetHearingByIdAsync(hearingId, cancellationToken);
        }

        public async Task<List<DisputeHearingDto>> GetHearingsByCaseIdAsync(
            Guid caseId,
            CancellationToken cancellationToken)
        {
            return await _monitoringRepository.GetHearingsByCaseIdAsync(caseId, cancellationToken);
        }

        public async Task<bool> UpdateAttendanceAsync(
            Guid hearingId,
            UpdateAttendanceDto dto,
            Guid userId,
            CancellationToken cancellationToken)
        {
            return await _monitoringRepository.UpdateAttendanceAsync(hearingId, dto, userId, cancellationToken);
        }

        public async Task<bool> UpdateProceedingsAsync(
            Guid hearingId,
            UpdateProceedingsDto dto,
            Guid userId,
            CancellationToken cancellationToken)
        {
            return await _monitoringRepository.UpdateProceedingsAsync(hearingId, dto, userId, cancellationToken);
        }

        public async Task<bool> SetNextHearingDateAsync(
            Guid hearingId,
            SetNextHearingDto dto,
            Guid userId,
            CancellationToken cancellationToken)
        {
            return await _monitoringRepository.SetNextHearingDateAsync(hearingId, dto, userId, cancellationToken);
        }

        public async Task<bool> ProceedExParteAsync(
            Guid hearingId,
            Guid userId,
            CancellationToken cancellationToken)
        {
            return await _monitoringRepository.ProceedExParteAsync(hearingId, userId, cancellationToken);
        }

        public async Task<bool> SubmitFinalOrderWithFileAsync(
            Guid hearingId,
            FinalOrderSubmissionDto dto,
            Guid userId,
            CancellationToken cancellationToken)
        {
            return await _monitoringRepository.SubmitFinalOrderWithFileAsync(hearingId, dto, userId, cancellationToken);
        }

        public async Task<DisputeCaseDetailsResponseDto?> GetCaseDetailsAsync(
            Guid caseId,
            Guid userId,
            CancellationToken cancellationToken)
        {
            // TODO: Add permission checking if needed (e.g., verify user has access to this case's court level)
            return await _monitoringRepository.GetCaseDetailsAsync(caseId, cancellationToken);
        }
    }
}
