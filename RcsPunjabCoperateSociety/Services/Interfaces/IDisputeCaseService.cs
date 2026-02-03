using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IDisputeCaseService
    {
        Task<DisputeCaseSummaryDto> RegisterDisputeAsync(DisputeCaseRegistrationDto request, Guid userId, CancellationToken cancellationToken);
        Task<DisputeCaseSummaryDto> UpdateDisputeCaseAsync(Guid caseId, DisputeCaseRegistrationDto request, Guid userId, CancellationToken cancellationToken);
        Task<bool> DeleteDisputeCaseAsync(Guid caseId, Guid userId, CancellationToken cancellationToken);
        Task<DisputeCase> GetDisputeCaseAsync(Guid caseId, CancellationToken cancellationToken);
        Task<object> InitiatePaymentAsync(Guid caseId, Guid userId, string returnUrl, CancellationToken cancellationToken);
        Task<bool> VerifyPaymentAsync(Guid caseId, object paymentData, CancellationToken cancellationToken);
        Task<DisputeDocument> UploadDocumentAsync(Guid caseId, Microsoft.AspNetCore.Http.IFormFile file, int? documentTypeId, Guid userId, CancellationToken cancellationToken);
        Task<IEnumerable<DisputeDocument>> GetDocumentsAsync(Guid caseId, CancellationToken cancellationToken);
        Task<IReadOnlyCollection<DisputeCaseSummaryDto>> GetMyDisputesAsync(Guid userId, CancellationToken cancellationToken);
    }
}
