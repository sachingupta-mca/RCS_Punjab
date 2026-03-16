using Dapper;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories;

public class AreaOfOperationMasterRepository : IAreaOfOperationMasterRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public AreaOfOperationMasterRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyCollection<AreaOfOperationMaster>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                id AS Id,
                name AS Name,
                location_type AS LocationType
            FROM public.area_of_operation_master
            ORDER BY id;";

        using var connection = _connectionFactory.CreateConnection();
        var timeoutToken = new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token;
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutToken);

        var result = await connection.QueryAsync<AreaOfOperationMaster>(
            new CommandDefinition(sql, cancellationToken: linkedCts.Token)
        );

        return result.ToList().AsReadOnly();
    }
}
