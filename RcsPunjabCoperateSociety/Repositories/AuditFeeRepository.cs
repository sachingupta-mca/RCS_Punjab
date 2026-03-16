using Dapper;
using Npgsql;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using System.Data;

public class AuditFeeRepository : IAuditFeeRepository
{
    private readonly IDbConnection _db;

    public AuditFeeRepository(IConfiguration configuration)
    {
        _db = new NpgsqlConnection(configuration.GetConnectionString("DefaultConnection"));
    }

    public async Task<decimal> GetAuditFeeAsync(long societyTypeId, decimal turnover)
    {
        string sql = @"
            SELECT fee_amount
            FROM audit_fee_master
            WHERE society_type_id = @SocietyTypeId
              AND is_active = TRUE
              AND (@Turnover BETWEEN min_turnover AND max_turnover);
        ";

        return await _db.ExecuteScalarAsync<decimal>(sql, new
        {
            SocietyTypeId = societyTypeId,
            Turnover = turnover
        });
    }

    public async Task<AuditFeePayment?> GetPaymentByAuditAsync(long auditId, string financialYear)
    {
        string sql = @"
            SELECT * FROM audit_fee_payment
            WHERE audit_id = @AuditId AND financial_year = @FinancialYear;
        ";

        return await _db.QueryFirstOrDefaultAsync<AuditFeePayment>(sql,
            new { AuditId = auditId, FinancialYear = financialYear });
    }

    public async Task<AuditFeePayment?> GetPaymentByIdAsync(long paymentId)
    {
        return await _db.QueryFirstOrDefaultAsync<AuditFeePayment>(
            "SELECT * FROM audit_fee_payment WHERE payment_id = @PaymentId",
            new { PaymentId = paymentId });
    }

    public async Task<long> CreatePaymentAsync(AuditFeePayment payment)
    {
        string sql = @"
            INSERT INTO audit_fee_payment
            (society_id, audit_id, financial_year, fee_amount, payment_status)
            VALUES
            (@SocietyId, @AuditId, @FinancialYear, @FeeAmount, @PaymentStatus)
            RETURNING payment_id;
        ";

        return await _db.ExecuteScalarAsync<long>(sql, payment);
    }

    public async Task UpdatePaymentAsync(AuditFeePayment payment)
    {
        string sql = @"
            UPDATE audit_fee_payment SET
                payment_status = @PaymentStatus,
                transaction_id = @TransactionId,
                payment_reference = @PaymentReference,
                receipt_no = @ReceiptNo,
                paid_on = @PaidOn
            WHERE payment_id = @PaymentId;
        ";

        await _db.ExecuteAsync(sql, payment);
    }

    public async Task<AuditFeeTaskDto?> GetAuditFeeTaskAsync(Guid societyId, long auditId)
    {
        string sql = @"
            SELECT
                afp.audit_id AS AuditId,
                afp.financial_year AS FinancialYear,
                afp.fee_amount AS FeeAmount,
                afp.payment_status AS PaymentStatus
            FROM audit_fee_payment afp
            JOIN audit_reports ar ON ar.audit_id = afp.audit_id
            WHERE afp.society_id = @SocietyId
              AND ar.audit_id = @AuditId
              AND ar.is_audit_completed = TRUE;
        ";

        return await _db.QueryFirstOrDefaultAsync<AuditFeeTaskDto>(sql,
            new { SocietyId = societyId, AuditId = auditId });
    }

    public async Task<AuditFeeReceiptDto?> GetReceiptAsync(long paymentId)
    {
        string sql = @"
            SELECT receipt_no AS ReceiptNo,
                   fee_amount AS FeeAmount,
                   paid_on AS PaidOn,
                   financial_year AS FinancialYear
            FROM audit_fee_payment
            WHERE payment_id = @PaymentId
              AND payment_status = 'PAID';
        ";

        return await _db.QueryFirstOrDefaultAsync<AuditFeeReceiptDto>(sql,
            new { PaymentId = paymentId });
    }
}
