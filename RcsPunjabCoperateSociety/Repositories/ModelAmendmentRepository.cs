using Dapper;
using System;
using System.Data;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class ModelAmendmentRepository : IModelAmendmentRepository
    {
        private readonly IDbConnection _connection;

        public ModelAmendmentRepository(IDbConnection connection)
        {
            _connection = connection;
        }

        public async Task<Guid> CreateAsync(
            string title,
            string description,
            string pdfPath,
            Guid createdBy)
        {
            var sql = @"
                INSERT INTO model_amendments
                (title, description, pdf_path, created_by)
                VALUES (@Title, @Description, @PdfPath, @CreatedBy)
                RETURNING model_amendment_id;
            ";

            return await _connection.ExecuteScalarAsync<Guid>(sql, new
            {
                Title = title,
                Description = description,
                PdfPath = pdfPath,
                CreatedBy = createdBy
            });
        }

        public async Task<dynamic?> GetByIdAsync(Guid modelAmendmentId)
        {
            var sql = @"
                SELECT model_amendment_id, title, description, pdf_path, created_at
                FROM model_amendments
                WHERE model_amendment_id = @Id AND is_active = TRUE;
            ";

            return await _connection.QueryFirstOrDefaultAsync(sql, new { Id = modelAmendmentId });
        }

        public async Task<IEnumerable<dynamic>> GetAllAsync()
        {
            var sql = @"
                SELECT model_amendment_id, title, description, pdf_path, created_at
                FROM model_amendments
                WHERE is_active = TRUE
                ORDER BY created_at DESC;
            ";

            return await _connection.QueryAsync(sql);
        }
    }
}
