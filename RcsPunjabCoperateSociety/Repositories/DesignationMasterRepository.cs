using Dapper;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories;

public class DesignationMasterRepository : IDesignationMasterRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DesignationMasterRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyCollection<DesignationMaster>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                id AS Id,
                name AS Name,
                hindi_name AS HindiName,
                local_name AS LocalName
            FROM public.designations_master
            ORDER BY name;";

        using var connection = _connectionFactory.CreateConnection();
        var timeoutToken = new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token;
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutToken);

        var result = await connection.QueryAsync<DesignationMaster>(
            new CommandDefinition(sql, cancellationToken: linkedCts.Token)
        );

        return result.ToList().AsReadOnly();
    }
}
