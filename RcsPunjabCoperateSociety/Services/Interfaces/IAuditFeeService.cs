using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IAuditFeeService
    {
        Task<AuditFeeTaskDto> GetAuditFeeTaskAsync(long societyId, long auditId);
        Task<long> InitiatePaymentAsync(InitiateAuditFeePaymentDto dto);
        Task<AuditFeeReceiptDto> ConfirmPaymentAsync(AuditFeePaymentCallbackDto dto);
        Task TriggerFeeTaskAsync(long societyId, long auditId);
    }
}
