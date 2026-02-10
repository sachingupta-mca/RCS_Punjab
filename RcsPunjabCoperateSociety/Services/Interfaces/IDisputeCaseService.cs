using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IDisputeCaseService
    {
        // Granular methods for multipart flow
        Task<DisputeCaseSummaryDto> SaveCaseDetailsAsync(DisputeCaseDetailsDto request, Guid createdByUserId, CancellationToken cancellationToken);
        Task<DisputeCaseSummaryDto> SavePartyDetailsAsync(DisputeCasePartyDetailsDto request, Guid updatedByUserId, CancellationToken cancellationToken);
        Task<DisputeCaseSummaryDto> SaveParticularsAsync(DisputeCaseParticularsDto request, Guid updatedByUserId, CancellationToken cancellationToken);
        Task<DisputeCaseSummaryDto> SubmitCaseAsync(DisputeCaseSubmissionDto request, Guid submittedByUserId, CancellationToken cancellationToken);
        Task<object> InitiatePaymentAsync(Guid caseId, Guid userId, string returnUrl, CancellationToken cancellationToken);
        Task<bool> VerifyPaymentAsync(Guid caseId, object paymentData, CancellationToken cancellationToken);
        Task<DisputeDocument> UploadDocumentAsync(Guid caseId, Microsoft.AspNetCore.Http.IFormFile file, int? documentTypeId, Guid userId, CancellationToken cancellationToken);
        Task<IEnumerable<DisputeDocument>> GetDocumentsAsync(Guid caseId, CancellationToken cancellationToken);
        Task<bool> DeleteCaseAsync(Guid caseId, Guid userId, CancellationToken cancellationToken);
        Task<IReadOnlyCollection<DisputeCaseSummaryDto>> GetMyDisputesAsync(Guid userId, CancellationToken cancellationToken);
        Task<DisputeCaseViewDto?> GetCaseByIdAsync(Guid caseId, CancellationToken cancellationToken);
        Task<(string FileName, byte[] Content, string ContentType)?> GetDocumentFileAsync(Guid caseId, Guid documentId, CancellationToken cancellationToken);
    }
}
