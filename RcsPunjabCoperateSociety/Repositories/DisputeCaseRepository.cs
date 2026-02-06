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
    public class DisputeCaseRepository : IDisputeCaseRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ILogger<DisputeCaseRepository> _logger;

        public DisputeCaseRepository(IDbConnectionFactory connectionFactory, ILogger<DisputeCaseRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        public async Task<DisputeCase> UpsertDisputeCaseAsync(DisputeCase disputeCase, Guid updatedByUserId, CancellationToken cancellationToken)
        {
            const string sql = @"
                INSERT INTO disputes_cases (
                    case_id,
                    status,
                    court_level,
                    dispute_category,
                    dispute_type,
                    petitioner_details,
                    respondent_details,
                    subject,
                    description_of_dispute,
                    cause_of_action,
                    relief_claimed,
                    is_verified,
                    created_on,
                    created_by,
                    updated_on,
                    updated_by
                ) VALUES (
                    @CaseId,
                    @Status,
                    @CourtLevel,
                    @DisputeCategory,
                    @DisputeType,
                    @PetitionerDetails::jsonb,
                    @RespondentDetails::jsonb,
                    @Subject,
                    @DescriptionOfDispute,
                    @CauseOfAction,
                    @ReliefClaimed,
                    @IsVerified,
                    COALESCE(@CreatedOn, NOW()),
                    @CreatedBy,
                    NOW(),
                    @UpdatedBy
                )
                ON CONFLICT (case_id) DO UPDATE SET
                    status = EXCLUDED.status,
                    court_level = EXCLUDED.court_level,
                    dispute_category = EXCLUDED.dispute_category,
                    dispute_type = EXCLUDED.dispute_type,
                    petitioner_details = EXCLUDED.petitioner_details,
                    respondent_details = EXCLUDED.respondent_details,
                    subject = EXCLUDED.subject,
                    description_of_dispute = EXCLUDED.description_of_dispute,
                    cause_of_action = EXCLUDED.cause_of_action,
                    relief_claimed = EXCLUDED.relief_claimed,
                    is_verified = EXCLUDED.is_verified,
                    updated_on = NOW(),
                    updated_by = EXCLUDED.updated_by
                RETURNING *;";

            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleAsync<DisputeCase>(new CommandDefinition(sql, new
            {
                disputeCase.CaseId,
                disputeCase.Status,
                disputeCase.CourtLevel,
                disputeCase.DisputeCategory,
                disputeCase.DisputeType,
                disputeCase.PetitionerDetails, 
                disputeCase.RespondentDetails, 
                disputeCase.Subject,
                disputeCase.DescriptionOfDispute,
                disputeCase.CauseOfAction,
                disputeCase.ReliefClaimed,
                disputeCase.IsVerified,
                CreatedOn = disputeCase.CreatedOn == default ? (DateTime?)null : disputeCase.CreatedOn,
                disputeCase.CreatedBy,
                UpdatedBy = updatedByUserId
            }, cancellationToken: cancellationToken));
        }

        public async Task<DisputeCase?> GetDisputeCaseAsync(Guid caseId, CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT 
                    case_id as CaseId,
                    case_number as CaseNumber,
                    filing_date as FilingDate,
                    status as Status,
                    court_level as CourtLevel,
                    dispute_category as DisputeCategory,
                    dispute_type as DisputeType,
                    petitioner_details as PetitionerDetails,
                    respondent_details as RespondentDetails,
                    subject as Subject,
                    description_of_dispute as DescriptionOfDispute,
                    cause_of_action as CauseOfAction,
                    relief_claimed as ReliefClaimed,
                    is_verified as IsVerified,
                    created_on as CreatedOn,
                    created_by as CreatedBy,
                    updated_on as UpdatedOn,
                    updated_by as UpdatedBy
                FROM disputes_cases 
                WHERE case_id = @CaseId";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<DisputeCase>(new CommandDefinition(sql, new { CaseId = caseId }, cancellationToken: cancellationToken));
        }

        public async Task<bool> UpdateStatusAsync(Guid caseId, string status, CancellationToken cancellationToken)
        {
            const string sql = "UPDATE disputes_cases SET status = @Status, updated_on = NOW() WHERE case_id = @CaseId";
            using var connection = _connectionFactory.CreateConnection();
            var rows = await connection.ExecuteAsync(new CommandDefinition(sql, new { CaseId = caseId, Status = status }, cancellationToken: cancellationToken));
            return rows > 0;
        }

        public async Task<bool> DeleteDisputeCaseAsync(Guid caseId, CancellationToken cancellationToken)
        {
            const string sql = "DELETE FROM disputes_cases WHERE case_id = @CaseId";
            using var connection = _connectionFactory.CreateConnection();
            var rows = await connection.ExecuteAsync(new CommandDefinition(sql, new { CaseId = caseId }, cancellationToken: cancellationToken));
            return rows > 0;
        }
        
        // public async Task<DisputeDocument> UpsertDocumentAsync(DisputeDocument document, CancellationToken cancellationToken)
        // {
        //      const string sql = @"
        //         INSERT INTO dispute_documents (
        //             document_id,
        //             case_id,
        //             document_type_id,
        //             original_file_name,
        //             storage_path,
        //             file_size_bytes,
        //             uploaded_on,
        //             uploaded_by
        //         ) VALUES (
        //             @DocumentId,
        //             @CaseId,
        //             @DocumentTypeId,
        //             @OriginalFileName,
        //             @StoragePath,
        //             @FileSizeBytes,
        //             NOW(),
        //             @UploadedBy
        //         )
        //         RETURNING *;";

        //     using var connection = _connectionFactory.CreateConnection();
        //     return await connection.QuerySingleAsync<DisputeDocument>(new CommandDefinition(sql, document, cancellationToken: cancellationToken));
        // }

        public async Task<string> GenerateNextCaseNumberAsync(string courtLevel, CancellationToken cancellationToken)
        {
            var currentYear = DateTime.UtcNow.Year;
            var prefix = $"{courtLevel}-LUD/DIS/{currentYear}/";
            
            // Get the latest case number for this court level and year
            const string sql = @"
                SELECT case_number
                FROM disputes_cases
                WHERE court_level = @CourtLevel
                  AND case_number LIKE @Pattern
                ORDER BY case_number DESC
                LIMIT 1";
            
            using var connection = _connectionFactory.CreateConnection();
            var latestCaseNumber = await connection.QuerySingleOrDefaultAsync<string>(
                new CommandDefinition(sql, new { CourtLevel = courtLevel, Pattern = $"{prefix}%" }, cancellationToken: cancellationToken));
            
            int nextSequence = 1;
            if (!string.IsNullOrEmpty(latestCaseNumber))
            {
                // Extract sequence number from the last case number
                var parts = latestCaseNumber.Split('/');
                if (parts.Length > 0 && int.TryParse(parts[^1], out int lastSequence))
                {
                    nextSequence = lastSequence + 1;
                }
            }
            
            return $"{prefix}{nextSequence:D4}";
        }

        public async Task<bool> UpdateCaseNumberAndFilingDateAsync(Guid caseId, string caseNumber, DateTime filingDate, CancellationToken cancellationToken)
        {
            const string sql = @"
                UPDATE disputes_cases 
                SET case_number = @CaseNumber, 
                    filing_date = @FilingDate,
                    updated_on = NOW()
                WHERE case_id = @CaseId";
            
            using var connection = _connectionFactory.CreateConnection();
            var rows = await connection.ExecuteAsync(new CommandDefinition(sql, new { CaseId = caseId, CaseNumber = caseNumber, FilingDate = filingDate }, cancellationToken: cancellationToken));
            return rows > 0;
        }

        public async Task<IReadOnlyCollection<DisputeCase>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken)
        {
             const string sql = @"
                SELECT 
                    case_id as CaseId,
                    case_number as CaseNumber,
                    filing_date as FilingDate,
                    status as Status,
                    court_level as CourtLevel,
                    dispute_category as DisputeCategory,
                    dispute_type as DisputeType,
                    petitioner_details as PetitionerDetails,
                    respondent_details as RespondentDetails,
                    subject as Subject,
                    description_of_dispute as DescriptionOfDispute,
                    cause_of_action as CauseOfAction,
                    relief_claimed as ReliefClaimed,
                    is_verified as IsVerified,
                    created_on as CreatedOn,
                    created_by as CreatedBy,
                    updated_on as UpdatedOn,
                    updated_by as UpdatedBy
                FROM disputes_cases 
                WHERE created_by = @ApplicantUserId AND status != 'DELETED' 
                ORDER BY created_on DESC";
             using var connection = _connectionFactory.CreateConnection();
             var result = await connection.QueryAsync<DisputeCase>(new CommandDefinition(sql, new { ApplicantUserId = applicantUserId }, cancellationToken: cancellationToken));
             return result.ToList();
        }
    }
}
