using Dapper;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

public class DistrictSeeder
{
    private readonly IDbConnection _db;

    private const string TargetStateCode = "PB";

    private static readonly IReadOnlyList<(int Code, string Name)> Districts = new List<(int, string)>
    {
        (27, "AMRITSAR"),
        (605, "BARNALA"),
        (28, "BATHINDA"),
        (29, "FARIDKOT"),
        (30, "FATEHGARH SAHIB"),
        (651, "FAZILKA"),
        (31, "FEROZEPUR"),
        (32, "GURDASPUR"),
        (33, "HOSHIARPUR"),
        (34, "JALANDHAR"),
        (35, "KAPURTHALA"),
        (36, "LUDHIANA"),
        (737, "MALERKOTLA"),
        (37, "MANSA"),
        (38, "MOGA"),
        (662, "PATHANKOT"),
        (41, "PATIALA"),
        (42, "RUPNAGAR"),
        (608, "S.A.S Nagar"),
        (43, "SANGRUR"),
        (40, "Shahid Bhagat Singh Nagar"),
        (39, "SRI MUKTSAR SAHIB"),
        (609, "Tarn Taran")
    };

    public DistrictSeeder(IDbConnection db)
    {
        _db = db;
    }

    public async Task SeedAsync()
    {
        var stateId = await _db.ExecuteScalarAsync<long?>(
            @"SELECT state_id
              FROM states_master
              WHERE LOWER(state_code) = LOWER(@StateCode)
              LIMIT 1",
            new { StateCode = TargetStateCode });

        if (!stateId.HasValue)
        {
            return;
        }

        foreach (var (code, name) in Districts)
        {
            var exists = await _db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (
                    SELECT 1
                    FROM districts_master
                    WHERE state_id = @StateId
                      AND district_code = @DistrictCode
                )",
                new { StateId = stateId.Value, DistrictCode = code });

            if (exists)
            {
                continue;
            }

            await _db.ExecuteAsync(
                @"INSERT INTO districts_master (state_id, district_code, district_name, is_active)
                  VALUES (@StateId, @DistrictCode, @DistrictName, TRUE)",
                new
                {
                    StateId = stateId.Value,
                    DistrictCode = code,
                    DistrictName = name
                });
        }
    }
}
