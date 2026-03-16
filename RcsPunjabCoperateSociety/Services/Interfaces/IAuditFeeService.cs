using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IAuditFeeService
    {
        Task<AuditFeeTaskDto> GetAuditFeeTaskAsync(Guid societyId, long auditId);
        Task<long> InitiatePaymentAsync(InitiateAuditFeePaymentDto dto);
        Task<AuditFeeReceiptDto> ConfirmPaymentAsync(AuditFeePaymentCallbackDto dto);
        Task TriggerFeeTaskAsync(Guid societyId, long auditId);
    }
}
