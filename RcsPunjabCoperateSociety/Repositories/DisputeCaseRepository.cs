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
                disputeCase.PetitionerDetails, // Passed as JSON string
                disputeCase.RespondentDetails, // Passed as JSON string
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
                    case_id as ResultCaseId, *,
                    case_id as CaseId,
                    created_by as CreatedBy,
                    updated_by as UpdatedBy,
                    status as Status
                FROM disputes_cases WHERE case_id = @CaseId";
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
        
        public async Task<DisputeDocument> UpsertDocumentAsync(DisputeDocument document, CancellationToken cancellationToken)
        {
             const string sql = @"
                INSERT INTO dispute_documents (
                    document_id,
                    case_id,
                    document_type_id,
                    original_file_name,
                    storage_path,
                    file_size_bytes,
                    uploaded_on,
                    uploaded_by
                ) VALUES (
                    @DocumentId,
                    @CaseId,
                    @DocumentTypeId,
                    @OriginalFileName,
                    @StoragePath,
                    @FileSizeBytes,
                    NOW(),
                    @UploadedBy
                )
                RETURNING *;";

            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleAsync<DisputeDocument>(new CommandDefinition(sql, document, cancellationToken: cancellationToken));
        }

        public async Task<IReadOnlyCollection<DisputeCase>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken)
        {
             // Assuming created_by is the applicant. Ideally, we check petitioner_details->'UserId' or similar if we stored it structurally,
             // but 'created_by' is a safe bet for the filing user.
             const string sql = "SELECT * FROM disputes_cases WHERE created_by = @ApplicantUserId AND status != 'DELETED' ORDER BY created_on DESC";
             using var connection = _connectionFactory.CreateConnection();
             var result = await connection.QueryAsync<DisputeCase>(new CommandDefinition(sql, new { ApplicantUserId = applicantUserId }, cancellationToken: cancellationToken));
             return result.ToList();
        }
    }
}
