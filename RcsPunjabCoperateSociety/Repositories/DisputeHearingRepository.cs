using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class DisputeHearingRepository : IDisputeHearingRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ILogger<DisputeHearingRepository> _logger;

        public DisputeHearingRepository(
            IDbConnectionFactory connectionFactory,
            ILogger<DisputeHearingRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        public async Task<DisputeHearing> CreateHearingAsync(DisputeHearing hearing, CancellationToken cancellationToken)
        {
            const string sql = @"
                INSERT INTO dispute_hearings (
                    hearing_id,
                    case_id,
                    hearing_date,
                    hearing_time,
                    proceedings,
                    internal_notes,
                    next_hearing_date,
                    status,
                    conducted_by,
                    created_on,
                    created_by,
                    updated_on,
                    updated_by
                ) VALUES (
                    @HearingId,
                    @CaseId,
                    @HearingDate,
                    @HearingTime,
                    @Proceedings,
                    @InternalNotes,
                    @NextHearingDate,
                    @Status,
                    @ConductedBy,
                    NOW(),
                    @CreatedBy,
                    NOW(),
                    @UpdatedBy
                )
                RETURNING *";

            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleAsync<DisputeHearing>(
                new CommandDefinition(sql, hearing, cancellationToken: cancellationToken));
        }

        public async Task<DisputeHearing?> GetHearingByIdAsync(Guid hearingId, CancellationToken cancellationToken)
        {
            const string sql = "SELECT * FROM dispute_hearings WHERE hearing_id = @HearingId";

            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<DisputeHearing>(
                new CommandDefinition(sql, new { HearingId = hearingId }, cancellationToken: cancellationToken));
        }

        public async Task<IReadOnlyCollection<DisputeHearing>> GetHearingsByCaseIdAsync(Guid caseId, CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT * 
                FROM dispute_hearings 
                WHERE case_id = @CaseId 
                ORDER BY hearing_date DESC";

            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QueryAsync<DisputeHearing>(
                new CommandDefinition(sql, new { CaseId = caseId }, cancellationToken: cancellationToken));
            
            return result.ToList();
        }

        public async Task<IReadOnlyCollection<DisputeHearing>> GetTodaysHearingsAsync(string courtLevel, CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT dh.* 
                FROM dispute_hearings dh
                INNER JOIN disputes_cases dc ON dh.case_id = dc.case_id
                WHERE dc.court_level = @CourtLevel
                  AND dh.hearing_date = CURRENT_DATE
                  AND dh.status IN ('SCHEDULED', 'CONDUCTED')
                ORDER BY dh.hearing_time";

            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QueryAsync<DisputeHearing>(
                new CommandDefinition(sql, new { CourtLevel = courtLevel }, cancellationToken: cancellationToken));
            
            return result.ToList();
        }

        public async Task<DisputeHearing> UpdateHearingAsync(DisputeHearing hearing, CancellationToken cancellationToken)
        {
            const string sql = @"
                UPDATE dispute_hearings 
                SET 
                    hearing_date = @HearingDate,
                    hearing_time = @HearingTime,
                    proceedings = @Proceedings,
                    internal_notes = @InternalNotes,
                    next_hearing_date = @NextHearingDate,
                    status = @Status,
                    conducted_by = @ConductedBy,
                    updated_on = NOW(),
                    updated_by = @UpdatedBy
                WHERE hearing_id = @HearingId
                RETURNING *";

            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleAsync<DisputeHearing>(
                new CommandDefinition(sql, hearing, cancellationToken: cancellationToken));
        }
    }
}
