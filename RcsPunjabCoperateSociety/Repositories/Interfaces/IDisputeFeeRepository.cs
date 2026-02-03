using System;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IDisputeFeeRepository
    {
        Task<DisputeFee> CreateAsync(DisputeFee fee, CancellationToken cancellationToken);
        Task UpdateAsync(DisputeFee fee, CancellationToken cancellationToken);
        Task<DisputeFee?> GetByCaseIdAsync(Guid caseId, CancellationToken cancellationToken);
        Task<DisputeFee?> GetByTransactionIdAsync(string transactionId, CancellationToken cancellationToken);
    }
}
