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

        Task<IReadOnlyCollection<DisputeCauselistItemDto>> GetUpcomingHearingsAsync(
            List<string>? courtLevels, 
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

        Task<DisputeHearingDto?> GetHearingByIdAsync(
            Guid hearingId, 
            CancellationToken cancellationToken);

        Task<List<DisputeHearingDto>> GetHearingsByCaseIdAsync(
            Guid caseId, 
            CancellationToken cancellationToken);

        // Case acceptance
        Task<bool> AcceptCaseAsync(
            Guid caseId, 
            Guid userId, 
            DateTime firstHearingDate, 
            TimeSpan? firstHearingTime,
            CancellationToken cancellationToken);

        // Final order submission
        Task<bool> SubmitFinalOrderAsync(
            Guid hearingId,
            FinalOrderDto dto, 
            Guid userId, 
            string? orderFilePath,
            CancellationToken cancellationToken);

        // Audit logging
        Task LogHearingActionAsync(
            string action, 
            Guid? hearingId, 
            Guid? caseId, 
            Guid userId, 
            string? additionalInfo,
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

        // Get complete case details with hearings and documents
        Task<DisputeCaseDetailsResponseDto?> GetCaseDetailsAsync(
            Guid caseId,
            CancellationToken cancellationToken);
    }
}
