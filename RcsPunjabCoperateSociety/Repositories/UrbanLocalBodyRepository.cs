using Dapper;
using Npgsql;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories;

public class UrbanLocalBodyRepository : IUrbanLocalBodyRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public UrbanLocalBodyRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyCollection<UrbanLocalBodyCategory>> GetCategoriesByStateAsync(int stateCode, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT DISTINCT 
                localbody_type_code AS LocalbodyTypeCode, 
                localbody_type_name AS LocalbodyTypeName, 
                localbody_type_name_hindi AS LocalbodyTypeNameHindi, 
                localbody_type_name_local_lang AS LocalbodyTypeNameLocalLang
            FROM public.urban_local_bodies_master 
            WHERE state_code = @StateCode
            ORDER BY localbody_type_name;";

        using var connection = _connectionFactory.CreateConnection();
        var timeoutToken = new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token;
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutToken);

        var result = await connection.QueryAsync<UrbanLocalBodyCategory>(
            new CommandDefinition(sql, new { StateCode = stateCode }, cancellationToken: linkedCts.Token)
        );

        return result.ToList().AsReadOnly();
    }

    public async Task<IReadOnlyCollection<UrbanLocalBody>> GetLocalBodiesByCategoryAsync(int stateCode, int categoryCode, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT 
                localbody_code AS LocalbodyCode, 
                local_body_name AS LocalBodyName, 
                local_body_name_hindi AS LocalBodyNameHindi, 
                local_body_name_local_lang AS LocalBodyNameLocalLang,
                localbody_type_code AS LocalbodyTypeCode
            FROM public.urban_local_bodies_master 
            WHERE state_code = @StateCode AND localbody_type_code = @CategoryCode
            ORDER BY local_body_name;";

        using var connection = _connectionFactory.CreateConnection();
        var timeoutToken = new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token;
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutToken);

        var result = await connection.QueryAsync<UrbanLocalBody>(
            new CommandDefinition(sql, new { StateCode = stateCode, CategoryCode = categoryCode }, cancellationToken: linkedCts.Token)
        );

        return result.ToList().AsReadOnly();
    }

    public async Task<IReadOnlyCollection<UlbWard>> GetWardsByLocalBodyAsync(int localBodyCode, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT 
                ward_code AS WardCode, 
                ward_name AS WardName, 
                ward_name_hindi AS WardNameHindi, 
                ward_name_local AS WardNameLocal, 
                local_body_code AS LocalBodyCode
            FROM public.ulb_ward_master
            WHERE local_body_code = @LocalBodyCode
            ORDER BY ward_name;";

        using var connection = _connectionFactory.CreateConnection();
        var timeoutToken = new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token;
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutToken);

        var result = await connection.QueryAsync<UlbWard>(
            new CommandDefinition(sql, new { LocalBodyCode = localBodyCode }, cancellationToken: linkedCts.Token)
        );

        return result.ToList().AsReadOnly();
    }
}
