using System.Data;
using Microsoft.Extensions.Options;
using Npgsql;
using RcsPunjabCoperateSociety.Configurations;

namespace RcsPunjabCoperateSociety.Helpers;

public class PostgresConnectionFactory : IDbConnectionFactory
{
    private readonly DatabaseOptions _options;

    public PostgresConnectionFactory(IOptions<DatabaseOptions> options)
    {
        _options = options.Value ?? throw new ArgumentNullException(nameof(options));
    }

    public IDbConnection CreateConnection()
    {
        return new NpgsqlConnection(_options.ConnectionString);
    }
}
