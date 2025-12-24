using Dapper;
using PaymentGatewayService.Interface;
using PaymentGatewayService.Models;
using System.Data;

namespace PaymentGatewayService.Repositories
{
    public class SbiepayPaymentRepository : IPaymentRepository
    {
        private readonly IDbConnection _db;

        public SbiepayPaymentRepository(IDbConnection dbConnection)
        {
            _db = dbConnection;
        }

        public async Task InsertPaymentLogAsync(PaymentLog log)
        {
            try
            {
                const string sql = @"
                INSERT INTO transactions
                (payment_id, order_id, user_id, payment_amount, payment_method, transaction_id, payment_gateway, currency, payment_date, payment_status, created_date, society_id)
                VALUES
                (@PaymentId, @OrderId, @UserId, @Amount, @PaymentMethod, @TransactionId, @PaymentGateway, @Currency, @PaymentDate, @PaymentStatus, @CreatedDate, @SocietyID);
                ";
                await EnsureOpenConnectionAsync();
                await _db.ExecuteAsync(sql, log);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"InsertPaymentLogAsync Error: {ex.Message}");
                throw;
            }
        }
        public async Task UpdatePaymentStatusAsync(PaymentLogUpdate log)
        {
            try
            {
                const string sql = @"
                UPDATE transactions
                SET payment_status = @Status,
                payment_date = @PaymentDate,
                WHERE transaction_id = @TransactionId;
                ";

                await EnsureOpenConnectionAsync();
                await _db.ExecuteAsync(sql, log);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UpdatePaymentStatusAsync Error: {ex.Message}");
                throw;
            }
        }

        public async Task<List<PaymentLog>> GetPaymentsDetails(Guid guidUserId)
        {
            const string sql = @"
               SELECT payment_id, order_id, user_id, payment_amount, payment_method, 
               transaction_id, payment_gateway, currency, payment_date, 
               payment_status, created_date 
               FROM transactions
               WHERE user_id = @UserId;   -- @UserId matches the anonymous object below
            ";

            await EnsureOpenConnectionAsync();
            var result = await _db.QueryAsync<PaymentLog>(sql, new { UserId = guidUserId });

            return result.ToList();
        }

        private async Task EnsureOpenConnectionAsync()
        {
            if (_db is System.Data.Common.DbConnection conn && conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync();
            }
        }
    }
}
