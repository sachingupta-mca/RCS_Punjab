using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs.AnnualReturn;

using AnnualReturnModel =
    RcsPunjabCoperateSociety.Models.AnnualReturn.AnnualReturn;

namespace RcsPunjabCoperateSociety.Repositories.AnnualReturn
{
    public class AnnualReturnRepository : IAnnualReturnRepository
    {
        private readonly IDbConnection _connection;
        private readonly ILogger<AnnualReturnRepository> _logger;

        public AnnualReturnRepository(
            IDbConnection connection,
            ILogger<AnnualReturnRepository> logger)
        {
            _connection = connection;
            _logger = logger;
        }

        public async Task<Guid> InsertAnnualReturnAsync(AnnualReturnModel annualReturn)
        {
            const string sql = @"
                INSERT INTO annual_returns (
                    annual_return_id,
                    society_id,
                    financial_year,
                    members_admitted,
                    members_terminated,
                    date_of_agm,
                    status,
                    is_locked,
                    filed_at
                )
                VALUES (
                    @AnnualReturnId,
                    @SocietyId,
                    @FinancialYear,
                    @MembersAdmitted,
                    @MembersTerminated,
                    @DateOfAgm,
                    @Status,
                    @IsLocked,
                    @FiledAt
                )
                RETURNING annual_return_id;
            ";

            return await _connection.ExecuteScalarAsync<Guid>(sql, annualReturn);
        }

        public async Task UpdateAnnualReturnAsync(
            AnnualReturnModel annualReturn,
            Guid userId)
        {
            const string sql = @"
                UPDATE annual_returns
                SET
                    financial_year = @FinancialYear,
                    members_admitted = @MembersAdmitted,
                    members_terminated = @MembersTerminated,
                    date_of_agm = @DateOfAgm,
                    updated_at = NOW()
                WHERE annual_return_id = @AnnualReturnId;
            ";

            await _connection.ExecuteAsync(sql, new
            {
                annualReturn.AnnualReturnId,
                annualReturn.FinancialYear,
                annualReturn.MembersAdmitted,
                annualReturn.MembersTerminated,
                annualReturn.DateOfAgm
            });
        }

        public async Task UpdateStatusAsync(
            Guid annualReturnId,
            string status,
            bool isLocked,
            Guid userId,
            DateTime? submittedAt,
            IDbTransaction tx)
        {
            const string sql = @"
                UPDATE annual_returns
                SET
                    status = @Status,
                    is_locked = CASE WHEN @Status = 'RETURNED_FOR_CORRECTION' OR @Status = 'AR_DRAFT' THEN FALSE ELSE TRUE END,
                    filed_at = COALESCE(@SubmittedAt, filed_at),
                    updated_at = NOW()
                WHERE annual_return_id = @AnnualReturnId;
            ";

            var rowsAffected = await tx.Connection.ExecuteAsync(sql, new
            {
                AnnualReturnId = annualReturnId,
                Status = status,
                SubmittedAt = submittedAt
            }, tx);
        }

        public async Task<AnnualReturnModel?> GetAnnualReturnByIdAsync(Guid annualReturnId)
        {
            return await _connection.QueryFirstOrDefaultAsync<AnnualReturnModel>(
                "SELECT * FROM annual_returns WHERE annual_return_id = @id",
                new { id = annualReturnId });
        }

        public async Task<AnnualReturnModel?> GetLatestAnnualReturnBySocietyAsync(Guid societyId)
        {
            return await _connection.QueryFirstOrDefaultAsync<AnnualReturnModel>(
                @"SELECT *
                  FROM annual_returns
                  WHERE society_id = @societyId
                  ORDER BY filed_at DESC
                  LIMIT 1",
                new { societyId });
        }

        public async Task<IEnumerable<AnnualReturnModel>> GetAnnualReturnBySocietyIdAsync(Guid societyId)
        {
            return await _connection.QueryAsync<AnnualReturnModel>(
                @"SELECT *
                  FROM annual_returns
                  WHERE society_id = @societyId
                  ORDER BY filed_at DESC",
                new { societyId });
        }

        public async Task<IEnumerable<AnnualReturnModel>> GetAllSubmittedAsync()
        {
            return await _connection.QueryAsync<AnnualReturnModel>(
                @"SELECT *
                  FROM annual_returns
                  WHERE status = 'FILED'
                  ORDER BY filed_at DESC");
        }

        public async Task<string?> GetStatusForUpdateAsync(
            Guid annualReturnId,
            IDbTransaction tx)
        {
            return await tx.Connection.ExecuteScalarAsync<string>(
                @"SELECT status
                  FROM annual_returns
                  WHERE annual_return_id = @AnnualReturnId
                  FOR UPDATE",
                new { AnnualReturnId = annualReturnId },
                tx);
        }

        public async Task<Guid> GetSocietyIDByUserID(SaveAnnualReturnRequestDto dto)
        {
            return await _connection.QueryFirstOrDefaultAsync<Guid>(
                @"SELECT society_id
                  FROM society_user_map
                  WHERE user_id = @UserId",
                new { UserId = dto.UserId });
        }

    }
}