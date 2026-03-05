using System;
using System.Data;
using System.Data.Common;
using System.Text.Json;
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
        using var transaction = connection.BeginTransaction();

        try
        {
            const string updateSql = @"
                UPDATE audit_thrift_credit_cooperative_society
                SET 
                    net_profit = @NetProfit,
                    cash_balance = @CashBalance,
                    previous_losses = @PreviousLosses,
                    are_they_non_earning = @AreTheyNonEarning,
                    fertilizer_account = @FertilizerAccount,
                    stock_fertilizer_balance = @StockFertilizerBalance,
                    advances_outstanding = @AdvancesOutstanding,
                    cash_credit_fertilizer_balance = @CashCreditFertilizerBalance,
                    sales_during_audit_period = @SalesDuringAuditPeriod,
                    cash_credit_fertilizer_return = @CashCreditFertilizerReturn,
                    intrest_paid_fertilizer_during_audit_period = @InterestPaidFertilizer,
                    gross_profit_fertilizer = @GrossProfitFertilizer,
                    expenses_fertilizer_labor = @ExpensesFertilizerLabor,
                    difference_para_amt = @DifferenceParaAmt,
                    updated_at = NOW()
                WHERE calendar_id = @AuditId;"; 

            var rowsAffected = await connection.ExecuteAsync(updateSql, dto, transaction);

            if (rowsAffected == 0)
            {

                const string insertSql = @"
                    INSERT INTO audit_thrift_credit_cooperative_society (
                        calendar_id, status, 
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
                    );";

                await connection.ExecuteAsync(insertSql, dto, transaction);
            }

            transaction.Commit();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inserting financials for audit {AuditId}", dto.AuditId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task InsertLoansAsync(AuditLoansUpdateDto dto, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();

        try
        {
            var loanData = new 
            {
                ShortTerm = dto.ShortTerm,
                CattleFeed = dto.CattleFeed,
                Ec = dto.Ec,
                Mt = dto.Mt,
                CbLoanPayable = dto.CbLoanPayable,
                MembersLoanReceivable = dto.MembersLoanReceivable,
                InterestPaidLoan = dto.InterestPaidLoan,
                RecoveryInterestLoan = dto.RecoveryInterestLoan,
                BadDebts = dto.BadDebts
            };

            var jsonString = JsonSerializer.Serialize(loanData);

            const string sql = @"
                UPDATE audit_thrift_credit_cooperative_society 
                   SET loans_and_advances = @LoansJson,
                       updated_at = NOW()
                 WHERE calendar_id = @AuditId;";

            await connection.ExecuteAsync(sql, new 
            { 
                LoansJson = jsonString, 
                AuditId = dto.AuditId 
            }, transaction);

            transaction.Commit();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating loans for audit {AuditId}", dto.AuditId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task InsertChecklistAsync(AuditChecklistUpdateDto dto, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();

        try
        {
            var checklistData = new 
            {
                VerifiedAccountsList = dto.VerifiedAccountsList,
                InterestCheckedList = dto.InterestCheckedList,
                RecoverableLoansList = dto.RecoverableLoansList,
                RecoverableInterestList = dto.RecoverableInterestList
            };

            var jsonString = JsonSerializer.Serialize(checklistData);

            const string sql = @"
                UPDATE audit_thrift_credit_cooperative_society 
                   SET checklist = @ChecklistJson,
                       updated_at = NOW()
                 WHERE calendar_id = @AuditId;";

            await connection.ExecuteAsync(sql, new 
            { 
                ChecklistJson = jsonString, 
                AuditId = dto.AuditId 
            }, transaction);

            transaction.Commit();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating checklist for audit {AuditId}", dto.AuditId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task InsertGeneralObservationsAsync(AuditGeneralUpdateDto dto, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();

        try
        {
            var generalData = new 
            {
                PhysicalVerification = dto.PhysicalVerification,
                SchemeRuralWorldBank = dto.SchemeRuralWorldBank,
                OutstandingMarginalMoney = dto.OutstandingMarginalMoney,
                OutstandingCashCreditEc = dto.OutstandingCashCreditEc,
                ClosingStockEc = dto.ClosingStockEc,
                IsSocietyInLoss = dto.IsSocietyInLoss,
                LossReasons = dto.LossReasons,
                IsSocietyInProfit = dto.IsSocietyInProfit,
                OtherRemarks = dto.OtherRemarks
            };

            var jsonString = JsonSerializer.Serialize(generalData);

            const string sql = @"
                UPDATE audit_thrift_credit_cooperative_society 
                   SET general = @GeneralJson,
                       updated_at = NOW()
                 WHERE calendar_id = @AuditId;";

            await connection.ExecuteAsync(sql, new 
            { 
                GeneralJson = jsonString, 
                AuditId = dto.AuditId 
            }, transaction);

            transaction.Commit();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating general observations for audit {AuditId}", dto.AuditId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task InsertQuestionnaireAnswersAsync(AuditQuestionnaireSubmitDto dto, int societyTypeId, Guid reportId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();

        try
        {
            const string upsertSql = @"
                INSERT INTO audit_society_answer (
                    id, 
                    society_type_id, 
                    society_audit_id, 
                    question_id, 
                    answer, 
                    created_by, 
                    updated_by, 
                    created_at, 
                    updated_at
                ) VALUES (
                    DEFAULT, 
                    @SocietyTypeId, 
                    @ReportId, 
                    @QuestionId, 
                    @AnswerJson, 
                    NULL, 
                    NULL, 
                    NOW(), 
                    NOW()
                )
                ON CONFLICT (society_audit_id, question_id) 
                DO UPDATE SET
                    answer = EXCLUDED.answer,
                    updated_by = NULL,
                    updated_at = NOW();";


            foreach (var ans in dto.Answers)
            {
                await connection.ExecuteAsync(upsertSql, new 
                {
                    SocietyTypeId = societyTypeId,
                    ReportId = reportId,     
                    QuestionId = ans.QuestionId,
                    AnswerJson = ans.AnswerJson
                }, transaction);
            }

            transaction.Commit();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving questionnaire answers for audit {AuditId}", dto.AuditId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task SaveAuditParasAsync(Guid reportId, int societyTypeId, List<AuditParaItemDto> paras, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();

        try
        {
            const string deleteSql = "DELETE FROM audit_society_audit_para WHERE society_audit_id = @ReportId";
            await connection.ExecuteAsync(deleteSql, new { ReportId = reportId }, transaction);

            if (paras != null && paras.Any())
            {
                const string insertSql = @"
                    INSERT INTO audit_society_audit_para 
                    (
                        id,
                        society_type_id,
                        society_audit_id,
                        audit_para_title,
                        audit_para_amt,
                        audit_para_desc,
                        audit_para_status,
                        created_at,
                        updated_at
                    ) 
                    VALUES 
                    (
                        DEFAULT,
                        @SocietyTypeId,
                        @ReportId,
                        @ParaTitle,
                        @AmountInvolved,
                        @ParaDescription,
                        'ACTIVE',
                        NOW(),
                        NOW()
                    )";

                foreach (var para in paras)
                {
                    await connection.ExecuteAsync(insertSql, new 
                    {
                        SocietyTypeId = societyTypeId,
                        ReportId = reportId,
                        ParaTitle = para.ParaTitle,
                        AmountInvolved = para.AmountInvolved, 
                        ParaDescription = para.ParaDescription
                    }, transaction);
                }
            }

            transaction.Commit();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving audit paras for Report {ReportId}", reportId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task<AuditAttachmentDto> InsertAuditDocumentAsync(int societyTypeId, Guid reportId, string attachmentType, string attachmentTitle, string? attachmentDesc, string originalFileName, string storagePath, string status, CancellationToken cancellationToken)
    {
        const string insertSql = @"
            INSERT INTO audit_society_documents (
                society_type_id, society_audit_id, audit_attachment_type, 
                audit_attachment_title, audit_attachment_desc, original_file_name, storage_path, created_at, updated_at
            ) VALUES (
                @SocietyTypeId, @ReportId, @AttachmentType, 
                @AttachmentTitle, @AttachmentDesc, @OriginalFileName, @StoragePath, NOW(), NOW()
            )
            RETURNING 
                id as DocumentId, 
                audit_attachment_type as AttachmentType,
                audit_attachment_title as AttachmentTitle,
                audit_attachment_desc as AttachmentDescription,
                original_file_name as FileName, 
                storage_path as FileUrl;";

        string updateStatusSql = @"
            UPDATE audit_thrift_credit_cooperative_society 
            SET updated_at = NOW()";

        if (status == "SUBMITTED")
        {
            updateStatusSql += ", status = 'AR_SUBMITTED' ";
        }
        
        updateStatusSql += " WHERE id = @ReportId;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        
        using var transaction = connection.BeginTransaction();

        try 
        {
            var result = await connection.QuerySingleAsync<AuditAttachmentDto>(
                insertSql, 
                new {
                    SocietyTypeId = societyTypeId,
                    ReportId = reportId,
                    AttachmentType = attachmentType,
                    AttachmentTitle = attachmentTitle,
                    AttachmentDesc = attachmentDesc,
                    OriginalFileName = originalFileName,
                    StoragePath = storagePath
                }, 
                transaction 
            );

            await connection.ExecuteAsync(
                updateStatusSql, 
                new { ReportId = reportId }, 
                transaction 
            );

            transaction.Commit();

            return result;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task UpdateReportStatusAsync(Guid reportId, string newStatus, IDbTransaction transaction)
    {
        const string sql = @"
            UPDATE audit_thrift_credit_cooperative_society 
            SET status = @Status,
                updated_at = NOW()
            WHERE id = @ReportId;";

        var rowsAffected = await transaction.Connection.ExecuteAsync(
            sql, 
            new 
            { 
                ReportId = reportId, 
                Status = newStatus 
            }, 
            transaction
        );

        if (rowsAffected == 0)
        {
            throw new InvalidOperationException($"Audit Report {reportId} not found while updating status.");
        }
    }

    public async Task<Guid> GetAuditReportIdAsync(Guid calendarId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            SELECT id 
              FROM audit_thrift_credit_cooperative_society 
             WHERE calendar_id = @CalendarId;";

        var reportId = await connection.ExecuteScalarAsync<Guid?>(sql, new { CalendarId = calendarId });

        if (reportId == null)
            throw new InvalidOperationException($"No Audit Report found for Calendar ID {calendarId}. Please save Step 1 (Financials) first.");

        return reportId.Value;
    }

    public async Task<int> GetSocietyTypeIdAsync(Guid calendarId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            SELECT sm.type_of_society_id
              FROM audit_calendar ac
              JOIN society_master sm ON sm.society_id = ac.society_id
             WHERE ac.calendar_id = @CalendarId;";

        var result = await connection.ExecuteScalarAsync<int?>(sql, new { CalendarId = calendarId });

        if (result == null)
        {
            throw new InvalidOperationException($"Society Type not found for Calendar ID {calendarId}");
        }

        return result.Value;
    }

    public async Task<IEnumerable<AuditQuestionnaireResponseDto>> GetQuestionnaireWithAnswersAsync(Guid auditId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken: cancellationToken);

        var typeId = await GetSocietyTypeIdAsync(auditId, cancellationToken);
        Guid? reportId = null;
        try {
             reportId = await GetAuditReportIdAsync(auditId, cancellationToken);
        } catch {  }

        const string sql = @"
            SELECT 
                q.id AS QuestionId,
                COALESCE(a.answer, q.question) AS QuestionJson
            
            FROM audit_society_questionnaire q
            LEFT JOIN audit_society_answer a 
                   ON a.question_id = q.id 
                  AND a.society_audit_id = @ReportId 
            
            WHERE q.society_type_id = @TypeId
            ORDER BY q.created_at;";

        return await connection.QueryAsync<AuditQuestionnaireResponseDto>(sql, new 
        { 
            TypeId = typeId, 
            ReportId = reportId 
        });
    }

    public async Task<AuditReportMasterDto?> GetAuditReportAsync(Guid calendarId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            SELECT * FROM audit_thrift_credit_cooperative_society 
             WHERE calendar_id = @CalendarId;";

        var row = await connection.QuerySingleOrDefaultAsync(sql, new { CalendarId = calendarId });

        if (row == null) return null;

        var masterDto = new AuditReportMasterDto
        {
            AuditId = calendarId,
            Status = row.status,
            
            Financials = new AuditFinancialsUpdateDto
            {
                AuditId = calendarId, 
                NetProfit = row.net_profit,
                CashBalance = row.cash_balance,
                PreviousLosses = row.previous_losses,
                AreTheyNonEarning = row.are_they_non_earning,
                FertilizerAccount = row.fertilizer_account,
                StockFertilizerBalance = row.stock_fertilizer_balance,
                AdvancesOutstanding = row.advances_outstanding,
                CashCreditFertilizerBalance = row.cash_credit_fertilizer_balance,
                SalesDuringAuditPeriod = row.sales_during_audit_period,
                CashCreditFertilizerReturn = row.cash_credit_fertilizer_return,
                InterestPaidFertilizer = row.intrest_paid_fertilizer_during_audit_period,
                GrossProfitFertilizer = row.gross_profit_fertilizer,
                ExpensesFertilizerLabor = row.expenses_fertilizer_labor,
                DifferenceParaAmt = row.difference_para_amt
            },

            Loans = string.IsNullOrEmpty(row.loans_and_advances) 
                ? null 
                : System.Text.Json.JsonSerializer.Deserialize<AuditLoansUpdateDto>(row.loans_and_advances),

            Checklist = string.IsNullOrEmpty(row.checklist) 
                ? null 
                : System.Text.Json.JsonSerializer.Deserialize<AuditChecklistUpdateDto>(row.checklist),

            General = string.IsNullOrEmpty(row.general) 
                ? null 
                : System.Text.Json.JsonSerializer.Deserialize<AuditGeneralUpdateDto>(row.general)
        };

        return masterDto;
    }

    public async Task<(IEnumerable<AuditQuestionnaireResponseDto> Data, int TotalCount)> GetQuestionnairePagedAsync(Guid auditId, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken: cancellationToken);

        var typeId = await GetSocietyTypeIdAsync(auditId, cancellationToken);
        Guid? reportId = null;
        try { reportId = await GetAuditReportIdAsync(auditId, cancellationToken); } catch { }

        string countSql = @"
            SELECT COUNT(*) 
            FROM audit_society_questionnaire 
            WHERE society_type_id = @TypeId;";

        string dataSql = @"
            SELECT 
                q.id AS QuestionId,
                COALESCE(a.answer, q.question) AS QuestionJson
            
            FROM audit_society_questionnaire q
            LEFT JOIN audit_society_answer a 
                ON a.question_id = q.id 
                AND a.society_audit_id = @ReportId 
            
            WHERE q.society_type_id = @TypeId
            ORDER BY q.created_at
            OFFSET @Skip LIMIT @Take;";

        string combinedSql = countSql + dataSql;

        using (var multi = await connection.QueryMultipleAsync(combinedSql, new 
        { 
            TypeId = typeId, 
            ReportId = reportId,
            Skip = (pageNumber - 1) * pageSize,
            Take = pageSize 
        }))
        {
            var totalCount = await multi.ReadFirstAsync<int>();
            var data = await multi.ReadAsync<AuditQuestionnaireResponseDto>();
            
            return (data, totalCount);
        }
    }

    public async Task<List<AuditParaItemDto>> GetAuditParasAsync(Guid reportId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            SELECT 
                audit_para_title as ParaTitle,
                audit_para_desc as ParaDescription,
                audit_para_amt as AmountInvolved
            FROM audit_society_audit_para
            WHERE society_audit_id = @ReportId 
            ORDER BY created_at;";

        var result = await connection.QueryAsync<AuditParaItemDto>(sql, new { ReportId = reportId });
        return result.AsList();
    }

    public async Task<List<AuditAttachmentDto>> GetAttachmentsAsync(Guid reportId, CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT 
                id as DocumentId,
                audit_attachment_type as AttachmentType,
                audit_attachment_title as AttachmentTitle,
                audit_attachment_desc as AttachmentDescription,
                original_file_name as FileName,
                storage_path as FileUrl
            FROM audit_society_documents
            WHERE society_audit_id = @ReportId
            ORDER BY created_at DESC;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        var result = await connection.QueryAsync<AuditAttachmentDto>(sql, new { ReportId = reportId });
        return result.ToList();
    }

    public async Task<AuditAttachmentDto?> GetAttachmentByIdAsync(Guid documentId, CancellationToken ct)
    {
        const string sql = @"
            SELECT 
                id as DocumentId,
                audit_attachment_type as AttachmentType,
                audit_attachment_title as AttachmentTitle,
                original_file_name as FileName,
                storage_path as FileUrl
            FROM audit_society_documents
            WHERE id = @DocumentId";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, ct);
        return await connection.QuerySingleOrDefaultAsync<AuditAttachmentDto>(sql, new { DocumentId = documentId });
    }

    public async Task DeleteAllAttachmentsAsync(Guid reportId, CancellationToken ct)
    {
        const string sql = "DELETE FROM audit_society_documents WHERE society_audit_id = @ReportId";
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, ct);
        await connection.ExecuteAsync(sql, new { ReportId = reportId });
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