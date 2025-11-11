using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface IApplicationRegistrationService
{
    Task<ApplicationRegistrationSummaryDto> SaveSocietyContactDetailsAsync(SocietyContactDetailsRequestDto request, CancellationToken cancellationToken);
    Task<ApplicationRegistrationSummaryDto> SaveMembersAsync(MembersUpsertRequestDto request, CancellationToken cancellationToken);
    Task<ApplicationRegistrationSummaryDto> SaveDocumentsAndFeesAsync(DocumentsAndFeeRequestDto request, CancellationToken cancellationToken);
    Task<ApplicationRegistrationSummaryDto> SubmitApplicationAsync(ApplicationSubmissionRequestDto request, CancellationToken cancellationToken);
    Task<ApplicationRegistrationSummaryDto?> GetByIdAsync(Guid applicationId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ApplicationRegistrationSummaryDto>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken);
}
