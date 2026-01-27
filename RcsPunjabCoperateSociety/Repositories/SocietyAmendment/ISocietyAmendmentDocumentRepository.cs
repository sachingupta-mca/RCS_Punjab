using RcsPunjabCoperateSociety.Models.SocietyAmendment;

namespace RcsPunjabCoperateSociety.Repositories.SocietyAmendment
{
    public interface ISocietyAmendmentDocumentRepository
    {
        
        /// Deactivate previously uploaded document of same type (re-upload allowed)
        Task DeactivateAsync(Guid amendmentId, string documentType);


        /// Insert new document metadata
        Task InsertAsync(SocietyAmendmentDocument document);

        /// Get active document types for mandatory validation at submit
        Task<List<string>> GetActiveDocumentTypes(Guid amendmentId);


        Task<IEnumerable<SocietyAmendmentDocument>> GetByAmendmentIdAsync(Guid amendmentId);

        Task<SocietyAmendmentDocument?> GetByTypeAsync(Guid amendmentId, string documentType);

    }
}
