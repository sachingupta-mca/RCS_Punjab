using Dapper;
using System.Data;
using System.Threading.Tasks;

public class StateSeeder
{
    private readonly IDbConnection _db;

    private const string TargetStateCode = "PB";
    private const string TargetStateName = "Punjab";

    public StateSeeder(IDbConnection db)
    {
        _db = db;
    }

    public async Task SeedAsync()
    {
        var exists = await _db.ExecuteScalarAsync<bool>(
            @"SELECT EXISTS (
                SELECT 1
                FROM states_master
                WHERE LOWER(state_code) = LOWER(@StateCode)
            )",
            new { StateCode = TargetStateCode });

        if (exists)
        {
            return;
        }

        await _db.ExecuteAsync(
            @"INSERT INTO states_master (state_code, state_name, is_active)
              VALUES (@StateCode, @StateName, TRUE)",
            new { StateCode = TargetStateCode, StateName = TargetStateName });
    }
}
