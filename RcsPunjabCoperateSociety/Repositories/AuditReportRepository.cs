using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Helpers; 
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories;

public class AuditReportRepository : IAuditReportRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<AuditReportRepository> _logger;

    public AuditReportRepository(
        IDbConnectionFactory connectionFactory, 
        ILogger<AuditReportRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task InsertFinancialsAsync(AuditFinancialsUpdateDto dto, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            INSERT INTO audit_thrift_credit_cooperative_society (
                id, status, 
                net_profit, cash_balance, previous_losses, are_they_non_earning,
                fertilizer_account, stock_fertilizer_balance, advances_outstanding, 
                cash_credit_fertilizer_balance, sales_during_audit_period, 
                cash_credit_fertilizer_return, intrest_paid_fertilizer_during_audit_period, 
                gross_profit_fertilizer, expenses_fertilizer_labor, difference_para_amt,
                created_at, updated_at
            ) VALUES (
                @AuditId, 'DRAFT', 
                @NetProfit, @CashBalance, @PreviousLosses, @AreTheyNonEarning,
                @FertilizerAccount, @StockFertilizerBalance, @AdvancesOutstanding,
                @CashCreditFertilizerBalance, @SalesDuringAuditPeriod,
                @CashCreditFertilizerReturn, @InterestPaidFertilizer,
                @GrossProfitFertilizer, @ExpensesFertilizerLabor, @DifferenceParaAmt,
                NOW(), NOW()
            )
            ON CONFLICT (id) DO UPDATE SET
                net_profit = EXCLUDED.net_profit,
                cash_balance = EXCLUDED.cash_balance,
                previous_losses = EXCLUDED.previous_losses,
                are_they_non_earning = EXCLUDED.are_they_non_earning,
                fertilizer_account = EXCLUDED.fertilizer_account,
                stock_fertilizer_balance = EXCLUDED.stock_fertilizer_balance,
                advances_outstanding = EXCLUDED.advances_outstanding,
                cash_credit_fertilizer_balance = EXCLUDED.cash_credit_fertilizer_balance,
                sales_during_audit_period = EXCLUDED.sales_during_audit_period,
                cash_credit_fertilizer_return = EXCLUDED.cash_credit_fertilizer_return,
                intrest_paid_fertilizer_during_audit_period = EXCLUDED.intrest_paid_fertilizer_during_audit_period,
                gross_profit_fertilizer = EXCLUDED.gross_profit_fertilizer,
                expenses_fertilizer_labor = EXCLUDED.expenses_fertilizer_labor,
                difference_para_amt = EXCLUDED.difference_para_amt,
                updated_at = NOW();";

        var command = new CommandDefinition(sql, dto, cancellationToken: cancellationToken);
        await connection.ExecuteAsync(command);
    }

    private static async Task OpenConnectionAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        if (connection is DbConnection dbConnection)
        {
            await dbConnection.OpenAsync(cancellationToken);
        }
        else
        {
            connection.Open();
        }
    }
}