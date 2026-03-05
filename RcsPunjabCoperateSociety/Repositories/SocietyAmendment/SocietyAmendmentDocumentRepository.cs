using Dapper;
using System.Data;
using RcsPunjabCoperateSociety.Models.SocietyAmendment;


namespace RcsPunjabCoperateSociety.Repositories.SocietyAmendment
{
    public class SocietyAmendmentDocumentRepository : ISocietyAmendmentDocumentRepository
    {


        private readonly IDbConnection _connection;

        public SocietyAmendmentDocumentRepository(IDbConnection connection)
        {
            _connection = connection;
        }


        public async Task DeactivateAsync(Guid amendmentId, string documentType)
        {
            const string sql = @"
                UPDATE society_amendment_documents
                SET is_active = FALSE
                WHERE amendment_id = @AmendmentId
                  AND document_type = @DocumentType
                  AND is_active = TRUE;
            ";

            await _connection.ExecuteAsync(sql, new
            {
                AmendmentId = amendmentId,
                DocumentType = documentType
            });
        }

        public async Task InsertAsync(SocietyAmendmentDocument document)
        {
            const string sql = @"
                INSERT INTO society_amendment_documents
                (amendment_id, document_type,
                 original_file_name, stored_file_name, file_path,
                 mime_type, file_size,
                 uploaded_by,
                 uploaded_at, is_active)
                VALUES
                (@AmendmentId, @DocumentType,
                 @OriginalFileName, @StoredFileName, @FilePath,
                 @MimeType, @FileSize,
                 @UploadedBy,
                 NOW(), TRUE);
            ";

            await _connection.ExecuteAsync(sql, document);
        }

        public async Task<List<string>> GetActiveDocumentTypes(Guid amendmentId)
        {
            const string sql = @"
                SELECT document_type
                FROM society_amendment_documents
                WHERE amendment_id = @AmendmentId
                  AND is_active = TRUE;
            ";

            var result = await _connection.QueryAsync<string>(sql, new
            {
                AmendmentId = amendmentId
            });

            return result.ToList();
        }

        public async Task<IEnumerable<SocietyAmendmentDocument>> GetByAmendmentIdAsync(Guid amendmentId)
        {
            return await _connection.QueryAsync<SocietyAmendmentDocument>(
                @"SELECT 
                    document_type AS DocumentType,
                    original_file_name AS OriginalFileName,
                    stored_file_name AS StoredFileName,
                    file_path AS FilePath,
                    mime_type AS MimeType,
                    file_size AS FileSize,
                    is_active AS IsActive,
                    uploaded_at AS UploadedAt,
                    uploaded_by AS UploadedBy
                  FROM society_amendment_documents
                  WHERE amendment_id = @amendmentId
                    AND is_active = TRUE",
                new { amendmentId }
            );
        }

        public Task DeactivateAsync(long amendmentId, string documentType)
        {
            throw new NotImplementedException();
        }
        public async Task<SocietyAmendmentDocument?> GetByTypeAsync(Guid amendmentId, string documentType)
        {
            const string sql = @"
                SELECT 
                    document_id AS DocumentId,
                    amendment_id AS AmendmentId,
                    document_type AS DocumentType,
                    original_file_name AS OriginalFileName,
                    stored_file_name AS StoredFileName,
                    file_path AS FilePath,
                    mime_type AS MimeType,
                    file_size AS FileSize,
                    is_active AS IsActive,
                    uploaded_at AS UploadedAt,
                    uploaded_by AS UploadedBy
                FROM society_amendment_documents
                WHERE amendment_id = @AmendmentId 
                  AND document_type = @DocumentType 
                  AND is_active = TRUE
                LIMIT 1;
            ";

            return await _connection.QueryFirstOrDefaultAsync<SocietyAmendmentDocument>(sql, new { AmendmentId = amendmentId, DocumentType = documentType });
        }
    }
}
