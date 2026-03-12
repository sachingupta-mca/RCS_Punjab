using Dapper;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using System.Data;

namespace RcsPunjabCoperateSociety.Repositories;

public class TypeOfAuditRepository : ITypeOfAuditRepository
{
    private readonly IDbConnection _connection;

    public TypeOfAuditRepository(IDbConnection connection)
    {
        _connection = connection;
    }

    public async Task<IReadOnlyCollection<TypeOfAudit>> GetAllAsync(CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT 
                type_id AS TypeId, 
                type_name AS TypeName, 
                description AS Description, 
                is_active AS IsActive
            FROM public.type_of_audit
            ORDER BY type_id";
        
        var result = await _connection.QueryAsync<TypeOfAudit>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return result.ToList().AsReadOnly();
    }

    public async Task<TypeOfAudit> CreateAsync(TypeOfAudit typeOfAudit, CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO public.type_of_audit (type_name, description, is_active)
            VALUES (@TypeName, @Description, @IsActive)
            RETURNING type_id AS TypeId, type_name AS TypeName, description AS Description, is_active AS IsActive";

        return await _connection.QuerySingleAsync<TypeOfAudit>(new CommandDefinition(sql, typeOfAudit, cancellationToken: cancellationToken));
    }
}
