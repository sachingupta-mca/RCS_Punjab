using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories;

public class RegistrationAuthorityRepository : IRegistrationAuthorityRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public RegistrationAuthorityRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyCollection<RegistrationAuthority>> GetAllAsync(CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT id as Id, name as Name, hindi_name as HindiName, local_name as LocalName, primary_activity_id as PrimaryActivityId 
            FROM public.registration_authorities_master
            ORDER BY name";
        
        var result = await connection.QueryAsync<RegistrationAuthority>(sql);
        return result.ToList().AsReadOnly();
    }

    public async Task<RegistrationAuthority?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT id as Id, name as Name, hindi_name as HindiName, local_name as LocalName, primary_activity_id as PrimaryActivityId 
            FROM public.registration_authorities_master
            WHERE id = @Id";
            
        return await connection.QuerySingleOrDefaultAsync<RegistrationAuthority>(sql, new { Id = id });
    }

    public async Task<IReadOnlyCollection<RegistrationAuthority>> GetByPrimaryActivityIdAsync(int primaryActivityId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        // 0 means applicable to all primary activities
        const string sql = @"
            SELECT id as Id, name as Name, hindi_name as HindiName, local_name as LocalName, primary_activity_id as PrimaryActivityId 
            FROM public.registration_authorities_master
            WHERE primary_activity_id = @PrimaryActivityId OR primary_activity_id = 0
            ORDER BY name";
            
        var result = await connection.QueryAsync<RegistrationAuthority>(sql, new { PrimaryActivityId = primaryActivityId });
        return result.ToList().AsReadOnly();
    }
}
