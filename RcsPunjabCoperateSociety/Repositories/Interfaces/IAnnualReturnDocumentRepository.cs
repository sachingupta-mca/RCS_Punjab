using RcsPunjabCoperateSociety.Models.AnnualReturn;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAnnualReturnDocumentRepository
    {
        
        /// Deactivate previously uploaded document of same type (re-upload allowed)
        Task DeactivateAsync(Guid annualReturnId, string documentType);


        /// Insert new document metadata
        Task InsertAsync(AnnualReturnDocument document);

        /// Get active document types for mandatory validation at submit
        Task<List<string>> GetActiveDocumentTypes(Guid annualReturnId);


        Task<IEnumerable<AnnualReturnDocument>> GetByAnnualReturnIdAsync(Guid annualReturnId);

        Task<AnnualReturnDocument?> GetByTypeAsync(Guid annualReturnId, string documentType);

    }
}
