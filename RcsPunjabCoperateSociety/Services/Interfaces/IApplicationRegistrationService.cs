using Microsoft.AspNetCore.Http;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface IApplicationRegistrationService
{
    Task<ApplicationRegistrationSummaryDto> SaveSocietyContactDetailsAsync(SocietyContactDetailsRequestDto request, CancellationToken cancellationToken);
    Task<ApplicationRegistrationSummaryDto> UpdateSocietyContactDetailsAsync(SocietyContactDetailsRequestDto request, CancellationToken cancellationToken);
    Task<ApplicationRegistrationSummaryDto> SaveMembersAsync(MembersUpsertRequestDto request, CancellationToken cancellationToken);
    Task<ApplicationRegistrationSummaryDto> SaveDocumentsAndFeesAsync(DocumentsAndFeeRequestDto request, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<DocumentRequirementStatusDto>> GetDocumentRequirementsAsync(Guid applicationId, CancellationToken cancellationToken);
    Task<DocumentUploadDto> UploadDocumentAsync(Guid applicationId, Guid uploadedByUserId, int documentTypeId, IFormFile file, Guid? documentId, CancellationToken cancellationToken);
    Task<string> UploadMemberDocumentAsync(Guid applicationId, Guid memberId, string documentType, IFormFile file, CancellationToken cancellationToken);
    Task<(string FileName, byte[] Content, string ContentType)?> GetDocumentAsync(Guid applicationId, Guid documentId, CancellationToken cancellationToken);
    Task<bool> DeleteDocumentAsync(Guid applicationId, Guid documentId, CancellationToken cancellationToken);
    Task<ApplicationRegistrationSummaryDto> SubmitApplicationAsync(ApplicationSubmissionRequestDto request, CancellationToken cancellationToken);
    Task<ApplicationRegistrationSummaryDto?> GetByIdAsync(Guid applicationId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ApplicationRegistrationSummaryDto>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken);
    Task<PagedResult<ApplicationRegistrationSummaryDto>> GetByApplicantPagedAsync(
        Guid applicantUserId,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);
    Task<bool> DeleteDraftAsync(Guid applicationId, CancellationToken cancellationToken);
    Task<IssueCertificateResponseDto> IssueCertificateAsync(Guid applicationId, IssueCertificateRequestDto request, Guid issuedByUserId, CancellationToken cancellationToken);
    Task<(string FileName, byte[] Content, string ContentType)?> GetCertificateAsync(Guid applicationId, CancellationToken cancellationToken);

    // ── v2: 7-step registration ─────────────────────────────────────────────
    Task<ApplicationRegistrationSummaryDto> SaveCommonFieldsAsync(ApplicationCommonFieldsRequestDto request, CancellationToken cancellationToken);
    Task<ApplicationRegistrationSummaryDto> SaveSocietyFormDataAsync(ApplicationSocietyFormDataRequestDto request, CancellationToken cancellationToken);
    Task<PaymentStatusDto> InitiateProcessingFeeAsync(InitiatePaymentRequestDto request, CancellationToken cancellationToken);
    Task<PaymentStatusDto> InitiateRegistrationFeeAsync(InitiatePaymentRequestDto request, CancellationToken cancellationToken);
    Task<PaymentStatusDto> ConfirmPaymentAsync(ConfirmPaymentRequestDto request, CancellationToken cancellationToken);
    Task<ApplicationPaymentSummaryDto> GetPaymentSummaryAsync(Guid applicationId, CancellationToken cancellationToken);
}
