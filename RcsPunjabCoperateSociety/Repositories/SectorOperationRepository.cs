using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories;

public class SectorOperationRepository : ISectorOperationRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public SectorOperationRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyCollection<SectorOperation>> GetAllAsync(CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT id as Id, name as Name, hindi_name as HindiName, local_name as LocalName 
            FROM public.sector_operations_master
            ORDER BY name";
        
        var result = await connection.QueryAsync<SectorOperation>(sql);
        return result.ToList().AsReadOnly();
    }

    public async Task<SectorOperation?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT id as Id, name as Name, hindi_name as HindiName, local_name as LocalName 
            FROM public.sector_operations_master
            WHERE id = @Id";
            
        return await connection.QuerySingleOrDefaultAsync<SectorOperation>(sql, new { Id = id });
    }
}
