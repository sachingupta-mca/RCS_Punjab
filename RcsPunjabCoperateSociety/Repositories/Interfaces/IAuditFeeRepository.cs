using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAuditFeeRepository
    {
        Task<decimal> GetAuditFeeAsync(long societyTypeId, decimal turnover);
        Task<AuditFeePayment?> GetPaymentByAuditAsync(long auditId, string financialYear);
        Task<AuditFeePayment?> GetPaymentByIdAsync(long paymentId);
        Task<long> CreatePaymentAsync(AuditFeePayment payment);
        Task UpdatePaymentAsync(AuditFeePayment payment);
        Task<AuditFeeTaskDto?> GetAuditFeeTaskAsync(Guid societyId, long auditId);
        Task<AuditFeeReceiptDto?> GetReceiptAsync(long paymentId);
    }
}
