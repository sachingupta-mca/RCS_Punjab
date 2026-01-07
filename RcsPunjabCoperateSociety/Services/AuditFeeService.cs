using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditFeeService : IAuditFeeService
    {
        private readonly IAuditFeeRepository _repo;
        private readonly ICommitteeRepository _societyRepo;
        private readonly IAuditReportRepository _reportRepo;

        public AuditFeeService(IAuditFeeRepository repo, ICommitteeRepository societyRepo, IAuditReportRepository reportRepo)
        {
            _repo = repo;
            _societyRepo = societyRepo;
            _reportRepo = reportRepo;
        }

        public async Task TriggerFeeTaskAsync(long societyId, long auditId)
        {
            // 1. Fetch society details (turnover and type)
            var society = await _societyRepo.GetByIdAsync(societyId);
            if (society == null) throw new Exception("Society not found");

            // 2. Fetch society type ID (helper needed or hardcoded for now)
            long societyTypeId = 1; // Placeholder: Need a way to map "PRIMARY" string to ID

            // 3. Calculate Fee Amount based on Rule 50
            decimal feeAmount = await _repo.GetAuditFeeAsync(societyTypeId, society.AnnualIncome);

            // 4. Create PENDING payment record (this triggers the task for the society)
            var payment = new AuditFeePayment
            {
                SocietyId = societyId,
                AuditId = auditId,
                FinancialYear = "2023-24", // Should be fetched from audit record
                FeeAmount = feeAmount,
                PaymentStatus = "PENDING"
            };

            await _repo.CreatePaymentAsync(payment);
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
