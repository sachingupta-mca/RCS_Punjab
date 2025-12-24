using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditFeeService : IAuditFeeService
    {
        private readonly IAuditFeeRepository _repo;

        public AuditFeeService(IAuditFeeRepository repo)
        {
            _repo = repo;
        }

        public async Task<AuditFeeTaskDto> GetAuditFeeTaskAsync(long societyId, long auditId)
        {
            return await _repo.GetAuditFeeTaskAsync(societyId, auditId);
        }

        public async Task<long> InitiatePaymentAsync(InitiateAuditFeePaymentDto dto)
        {
            var existing = await _repo.GetPaymentByAuditAsync(dto.AuditId, dto.FinancialYear);
            if (existing != null)
                return existing.PaymentId;

            var payment = new AuditFeePayment
            {
                SocietyId = dto.UserSoceityId,
                AuditId = dto.AuditId,
                FinancialYear = dto.FinancialYear,
                FeeAmount = 0, // calculated earlier
                PaymentStatus = "PENDING"
            };

            return await _repo.CreatePaymentAsync(payment);
        }

        public async Task<AuditFeeReceiptDto> ConfirmPaymentAsync(AuditFeePaymentCallbackDto dto)
        {
            var payment = await _repo.GetPaymentByIdAsync(dto.PaymentId);

            payment.PaymentStatus = "PAID";
            payment.TransactionId = dto.TransactionId;
            payment.PaymentReference = dto.PaymentReference;
            payment.PaidOn = DateTime.UtcNow;
            payment.ReceiptNo = $"AF-{DateTime.UtcNow.Ticks}";

            await _repo.UpdatePaymentAsync(payment);

            return await _repo.GetReceiptAsync(dto.PaymentId);
        }
    }
}
