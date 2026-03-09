using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories;

public class PrimaryActivityRepository : IPrimaryActivityRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public PrimaryActivityRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyCollection<PrimaryActivity>> GetAllAsync(CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT id, name, hindi_name as HindiName, local_name as LocalName, sector_of_operation as SectorOfOperation 
            FROM public.primary_activities_master
            ORDER BY name";
        
        var result = await connection.QueryAsync<PrimaryActivity>(sql);
        return result.ToList().AsReadOnly();
    }

    public async Task<PrimaryActivity?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT id as Id, name as Name, hindi_name as HindiName, local_name as LocalName, sector_of_operation as SectorOfOperation 
            FROM public.primary_activities_master
            WHERE id = @Id";
            
        return await connection.QuerySingleOrDefaultAsync<PrimaryActivity>(sql, new { Id = id });
    }

    public async Task<IReadOnlyCollection<PrimaryActivity>> GetBySectorOfOperationIdAsync(int sectorOfOperationId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT id as Id, name as Name, hindi_name as HindiName, local_name as LocalName, sector_of_operation as SectorOfOperation 
            FROM public.primary_activities_master
            WHERE sector_of_operation = @SectorOfOperationId
            ORDER BY name";
            
        var result = await connection.QueryAsync<PrimaryActivity>(sql, new { SectorOfOperationId = sectorOfOperationId });
        return result.ToList().AsReadOnly();
    }
}
