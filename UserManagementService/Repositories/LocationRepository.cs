using Dapper;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;

namespace UserManagementService.Repositories
{
    public class LocationRepository : ILocationRepository
    {
        private readonly IDbConnection _db;

        public LocationRepository(IDbConnection db)
        {
            _db = db;
        }

        public async Task<IEnumerable<LocationHierarchyRow>> GetHierarchyByStateCodeAsync(string stateCode)
        {
            const string sql = @"
                SELECT 
                    s.id AS StateId,
                    s.state_code AS StateCode,
                    s.name AS StateName,
                    d.id AS DistrictId,
                    d.district_code AS DistrictCode,
                    d.name AS DistrictName,
                    b.id AS BlockId,
                    b.block_code AS BlockCode,
                    b.name AS BlockName
                FROM states_master s
                LEFT JOIN districts_master d ON d.state_code = s.id AND d.is_active = TRUE
                LEFT JOIN block_master b ON b.district_code = d.id AND b.is_active = TRUE
                WHERE s.is_active = TRUE
                  -- AND s.state_code = @StateCode
                  AND s.state_code = 3
                ORDER BY d.name, b.name";

            return await _db.QueryAsync<LocationHierarchyRow>(sql, new { StateCode = stateCode });
        }

        public Task<IEnumerable<StateMaster>> GetStatesAsync()
        {
            const string sql = @"SELECT id AS StateId, state_code AS StateCode, name AS StateName, is_active AS IsActive
                                 FROM states_master
                                 ORDER BY name";
            return _db.QueryAsync<StateMaster>(sql);
        }

        public Task<StateMaster?> GetStateByIdAsync(long stateId)
        {
            const string sql = @"SELECT id AS StateId, state_code AS StateCode, name AS StateName, is_active AS IsActive
                                 FROM states_master WHERE id = @StateId";
            return _db.QueryFirstOrDefaultAsync<StateMaster>(sql, new { StateId = stateId });
        }

        public async Task<long> CreateStateAsync(StateMaster state)
        {
            const string sql = @"INSERT INTO states_master (state_code, name, is_active)
                                 VALUES (@StateCode, @StateName, @IsActive)
                                 RETURNING id";
            return await _db.ExecuteScalarAsync<long>(sql, state);
        }

        public Task<int> UpdateStateAsync(StateMaster state)
        {
            const string sql = @"UPDATE states_master
                                 SET state_code = @StateCode,
                                     name = @StateName,
                                     is_active = @IsActive
                                 WHERE id = @StateId";
            return _db.ExecuteAsync(sql, state);
        }

        public Task<int> DeleteStateAsync(long stateId)
        {
            const string sql = @"DELETE FROM states_master WHERE id = @StateId";
            return _db.ExecuteAsync(sql, new { StateId = stateId });
        }

        public Task<IEnumerable<DistrictMaster>> GetDistrictsByStateAsync(long stateId)
        {
            const string sql = @"SELECT district_id AS DistrictId, id AS StateId, district_code AS DistrictCode,
                                        district_name AS DistrictName, is_active AS IsActive
                                 FROM districts_master
                                 WHERE id = @StateId
                                 ORDER BY district_name";
            return _db.QueryAsync<DistrictMaster>(sql, new { StateId = stateId });
        }

        public Task<DistrictMaster?> GetDistrictByIdAsync(long districtId)
        {
            const string sql = @"SELECT district_id AS DistrictId, id AS StateId, district_code AS DistrictCode,
                                        district_name AS DistrictName, is_active AS IsActive
                                 FROM districts_master
                                 WHERE district_id = @DistrictId";
            return _db.QueryFirstOrDefaultAsync<DistrictMaster>(sql, new { DistrictId = districtId });
        }

        public async Task<long> CreateDistrictAsync(DistrictMaster district)
        {
            const string sql = @"INSERT INTO districts_master (id, district_code, district_name, is_active)
                                 VALUES (@StateId, @DistrictCode, @DistrictName, @IsActive)
                                 RETURNING district_id";
            return await _db.ExecuteScalarAsync<long>(sql, district);
        }

        public Task<int> UpdateDistrictAsync(DistrictMaster district)
        {
            const string sql = @"UPDATE districts_master
                                 SET district_code = @DistrictCode,
                                     district_name = @DistrictName,
                                     is_active = @IsActive
                                 WHERE district_id = @DistrictId";
            return _db.ExecuteAsync(sql, district);
        }

        public Task<int> DeleteDistrictAsync(long districtId)
        {
            const string sql = @"DELETE FROM districts_master WHERE district_id = @DistrictId";
            return _db.ExecuteAsync(sql, new { DistrictId = districtId });
        }

        public Task<IEnumerable<BlockMaster>> GetBlocksByDistrictAsync(long districtId)
        {
            const string sql = @"SELECT blockid AS BlockId, district_id AS DistrictId, blockcode AS BlockCode,
                                        blockname AS BlockName, is_active AS IsActive
                                 FROM block_master
                                 WHERE district_id = @DistrictId
                                 ORDER BY blockname";
            return _db.QueryAsync<BlockMaster>(sql, new { DistrictId = districtId });
        }

        public Task<BlockMaster?> GetBlockByIdAsync(long blockId)
        {
            const string sql = @"SELECT blockid AS BlockId, district_id AS DistrictId, blockcode AS BlockCode,
                                        blockname AS BlockName, is_active AS IsActive
                                 FROM block_master
                                 WHERE blockid = @BlockId";
            return _db.QueryFirstOrDefaultAsync<BlockMaster>(sql, new { BlockId = blockId });
        }

        public async Task<long> CreateBlockAsync(BlockMaster block)
        {
            const string sql = @"INSERT INTO block_master (district_id, blockcode, blockname, is_active)
                                 VALUES (@DistrictId, @BlockCode, @BlockName, @IsActive)
                                 RETURNING blockid";
            return await _db.ExecuteScalarAsync<long>(sql, block);
        }

        public Task<int> UpdateBlockAsync(BlockMaster block)
        {
            const string sql = @"UPDATE block_master
                                 SET blockcode = @BlockCode,
                                     blockname = @BlockName,
                                     is_active = @IsActive
                                 WHERE blockid = @BlockId";
            return _db.ExecuteAsync(sql, block);
        }

        public Task<int> DeleteBlockAsync(long blockId)
        {
            const string sql = @"DELETE FROM block_master WHERE blockid = @BlockId";
            return _db.ExecuteAsync(sql, new { BlockId = blockId });
        }


    }
}
