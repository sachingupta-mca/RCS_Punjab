using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class DisputeDocumentRepository : IDisputeDocumentRepository
    {
        private readonly IDbConnection _dbConnection;

        public DisputeDocumentRepository(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        public async Task<DisputeDocument> CreateAsync(DisputeDocument document, CancellationToken cancellationToken)
        {
            const string sql = @"
                INSERT INTO dispute_documents 
                (document_id, case_id, document_type_id, original_file_name, storage_path, file_size_bytes, uploaded_on, uploaded_by)
                VALUES 
                (@DocumentId, @CaseId, @DocumentTypeId, @OriginalFileName, @StoragePath, @FileSizeBytes, @UploadedOn, @UploadedBy)
                RETURNING *;
            ";

            return await _dbConnection.QuerySingleAsync<DisputeDocument>(sql, document);
        }

        public async Task<IEnumerable<DisputeDocument>> GetByCaseIdAsync(Guid caseId, CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT * FROM dispute_documents 
                WHERE case_id = @CaseId
                ORDER BY uploaded_on DESC;
            ";

            return await _dbConnection.QueryAsync<DisputeDocument>(sql, new { CaseId = caseId });
        }

        public async Task<DisputeDocument?> GetByIdAsync(Guid documentId, CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT * FROM dispute_documents 
                WHERE document_id = @DocumentId;
            ";

            return await _dbConnection.QuerySingleOrDefaultAsync<DisputeDocument>(sql, new { DocumentId = documentId });
        }
    }
}
