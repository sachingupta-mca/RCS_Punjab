using System.Data;
using Dapper;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class DisputeFeeRepository : IDisputeFeeRepository
    {
        private readonly IDbConnection _dbConnection;

        public DisputeFeeRepository(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        public async Task<DisputeFee> CreateAsync(DisputeFee fee, CancellationToken cancellationToken)
        {
            const string sql = @"
                INSERT INTO dispute_fees 
                (fee_id, case_id, calculated_amount, transaction_id, payment_status, gw_transaction_id, payment_date, created_on, created_by)
                VALUES 
                (@FeeId, @CaseId, @CalculatedAmount, @TransactionId, @PaymentStatus, @GwTransactionId, @PaymentDate, @CreatedOn, @CreatedBy)
                RETURNING *;
            ";

            return await _dbConnection.QuerySingleAsync<DisputeFee>(sql, fee);
        }

        public async Task UpdateAsync(DisputeFee fee, CancellationToken cancellationToken)
        {
            const string sql = @"
                UPDATE dispute_fees
                SET 
                    payment_status = @PaymentStatus,
                    gw_transaction_id = @GwTransactionId,
                    payment_date = @PaymentDate
                WHERE fee_id = @FeeId;
            ";

            await _dbConnection.ExecuteAsync(sql, fee);
        }

        public async Task<DisputeFee?> GetByCaseIdAsync(Guid caseId, CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT * FROM dispute_fees 
                WHERE case_id = @CaseId
                ORDER BY created_on DESC
                LIMIT 1;
            ";

            return await _dbConnection.QuerySingleOrDefaultAsync<DisputeFee>(sql, new { CaseId = caseId });
        }

        public async Task<DisputeFee?> GetByTransactionIdAsync(string transactionId, CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT * FROM dispute_fees 
                WHERE transaction_id = @TransactionId;
            ";

            return await _dbConnection.QuerySingleOrDefaultAsync<DisputeFee>(sql, new { TransactionId = transactionId });
        }
    }
}
