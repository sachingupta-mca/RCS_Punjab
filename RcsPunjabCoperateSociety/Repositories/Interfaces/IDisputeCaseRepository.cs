using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IDisputeCaseRepository
    {
        Task<DisputeCase> UpsertDisputeCaseAsync(DisputeCase disputeCase, Guid updatedByUserId, CancellationToken cancellationToken);
        Task<bool> DeleteDisputeCaseAsync(Guid caseId, CancellationToken cancellationToken);
        Task<DisputeCase?> GetDisputeCaseAsync(Guid caseId, CancellationToken cancellationToken);
        Task<bool> UpdateStatusAsync(Guid caseId, string status, CancellationToken cancellationToken);
        Task<string> GenerateNextCaseNumberAsync(string courtLevel, CancellationToken cancellationToken);
        Task<bool> UpdateCaseNumberAndFilingDateAsync(Guid caseId, string caseNumber, DateTime filingDate, CancellationToken cancellationToken);
        // Task<DisputeDocument> UpsertDocumentAsync(DisputeDocument document, CancellationToken cancellationToken);
        Task<IReadOnlyCollection<DisputeCase>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken);
    }
}
