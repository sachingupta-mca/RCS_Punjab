using System.Data;

namespace RcsPunjabCoperateSociety.Helpers;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}
