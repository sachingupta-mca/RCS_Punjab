using Dapper;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

public class BlockSeeder
{
    private readonly IDbConnection _db;

    public BlockSeeder(IDbConnection db)
    {
        _db = db;
    }

    public async Task SeedAsync()
    {
        var blocks = new List<BlockData>
        {
            
        };

        foreach (var block in blocks)
        {
            var exists = await _db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (
                    SELECT 1
                    FROM block_master
                    WHERE state_code = @StateCode
                      AND district_code = @DistrictCode
                      AND block_code = @BlockCode
                )",
                block);

            if (!exists)
            {
                await _db.ExecuteAsync(
                    @"INSERT INTO block_master
                      (id, state_code, district_code, block_code, name, hindi_name, local_name, is_active)
                      VALUES
                      (@Id, @StateCode, @DistrictCode, @BlockCode, @Name, @HindiName, @LocalName, TRUE)",
                    block);
            }
        }
    }

    private class BlockData
    {
        public long Id { get; set; }
        public int StateCode { get; set; }
        public int DistrictCode { get; set; }
        public int BlockCode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string HindiName { get; set; } = string.Empty;
        public string LocalName { get; set; } = string.Empty;
    }
}
