using Dapper;
using System.Data;
using System.Threading.Tasks;

public class DocumentTypeSeeder
{
    private readonly IDbConnection _db;

    public DocumentTypeSeeder(IDbConnection db)
    {
        _db = db;
    }

    public async Task SeedAsync()
    {
        // Ensure FIELD_REPORT exists
        const string checkSql = "SELECT 1 FROM document_type WHERE document_type_name = @Name";
        const string insertSql = @"
            INSERT INTO document_type (document_type_name, description)
            VALUES (@Name, @Description)";

        var exists = await _db.ExecuteScalarAsync<bool>(checkSql, new { Name = "FIELD_REPORT" });

        if (!exists)
        {
            await _db.ExecuteAsync(insertSql, new
            {
                Name = "FIELD_REPORT",
                Description = "Field Inspection Report by Inspector"
            });
        }
    }
}
