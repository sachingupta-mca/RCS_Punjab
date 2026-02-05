using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IDisputeDocumentRepository
    {
        Task<DisputeDocument> CreateAsync(DisputeDocument document, CancellationToken cancellationToken);
        Task<IEnumerable<DisputeDocument>> GetByCaseIdAsync(Guid caseId, CancellationToken cancellationToken);
        Task<DisputeDocument?> GetByIdAsync(Guid documentId, CancellationToken cancellationToken);
    }
}
