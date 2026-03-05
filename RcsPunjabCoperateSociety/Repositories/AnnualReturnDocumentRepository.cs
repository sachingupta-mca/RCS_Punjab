using Dapper;
using System.Data;
using RcsPunjabCoperateSociety.Models.AnnualReturn;
using RcsPunjabCoperateSociety.Repositories.Interfaces;


namespace RcsPunjabCoperateSociety.Repositories.AnnualReturn
{
    public class AnnualReturnDocumentRepository : IAnnualReturnDocumentRepository
    {


        private readonly IDbConnection _connection;

        public AnnualReturnDocumentRepository(IDbConnection connection)
        {
            _connection = connection;
        }


        public async Task DeactivateAsync(Guid annualReturnId, string documentType)
        {
            const string sql = @"
                UPDATE annual_return_documents
                SET is_active = FALSE
                WHERE annual_return_id = @AnnualReturnId
                  AND document_type = @DocumentType
                  AND is_active = TRUE;
            ";

            await _connection.ExecuteAsync(sql, new
            {
                AnnualReturnId = annualReturnId,
                DocumentType = documentType
            });
        }

        public async Task InsertAsync(AnnualReturnDocument document)
        {
            const string sql = @"
                INSERT INTO annual_return_documents
                (annual_return_id, document_type,
                 original_file_name, stored_file_name, file_path,
                 mime_type, file_size,
                 uploaded_at, is_active)
                VALUES
                (@AnnualReturnId, @DocumentType,
                 @OriginalFileName, @StoredFileName, @FilePath,
                 @MimeType, @FileSize,
                 NOW(), TRUE);
            ";

            await _connection.ExecuteAsync(sql, document);
        }

        public async Task<List<string>> GetActiveDocumentTypes(Guid annualReturnId)
        {
            const string sql = @"
                SELECT document_type
                FROM annual_return_documents
                WHERE annual_return_id = @AnnualReturnId
                  AND is_active = TRUE;
            ";

            var result = await _connection.QueryAsync<string>(sql, new
            {
                AnnualReturnId = annualReturnId
            });

            return result.ToList();
        }

        public async Task<IEnumerable<AnnualReturnDocument>> GetByAnnualReturnIdAsync(Guid annualReturnId)
        {
            return await _connection.QueryAsync<AnnualReturnDocument>(
                @"SELECT 
                    document_type AS DocumentType,
                    original_file_name AS OriginalFileName,
                    stored_file_name AS StoredFileName,
                    file_path AS FilePath,
                    mime_type AS MimeType,
                    file_size AS FileSize,
                    is_active AS IsActive,
                    uploaded_at AS UploadedAt
                  FROM annual_return_documents
                  WHERE annual_return_id = @annualReturnId
                    AND is_active = TRUE",
                new { annualReturnId }
            );
        }

        public Task DeactivateAsync(long annualReturnId, string documentType)
        {
            throw new NotImplementedException();
        }
        public async Task<AnnualReturnDocument?> GetByTypeAsync(Guid annualReturnId, string documentType)
        {
            const string sql = @"
                SELECT 
                    annual_return_document_id AS DocumentId,
                    annual_return_id AS AnnualReturnId,
                    document_type AS DocumentType,
                    original_file_name AS OriginalFileName,
                    stored_file_name AS StoredFileName,
                    file_path AS FilePath,
                    mime_type AS MimeType,
                    file_size AS FileSize,
                    is_active AS IsActive,
                    uploaded_at AS UploadedAt
                FROM annual_return_documents
                WHERE annual_return_id = @AnnualReturnId 
                  AND document_type = @DocumentType 
                  AND is_active = TRUE
                LIMIT 1;
            ";

            return await _connection.QueryFirstOrDefaultAsync<AnnualReturnDocument>(sql, new { AnnualReturnId = annualReturnId, DocumentType = documentType });
        }
    }
}
