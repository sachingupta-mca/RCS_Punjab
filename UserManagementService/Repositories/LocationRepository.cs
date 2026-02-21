using Dapper;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using UserManagementService.DTOs.User;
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
            const string sql = @"SELECT id AS DistrictId, state_code AS StateId, district_code AS DistrictCode,
                                        name AS DistrictName, is_active AS IsActive
                                 FROM districts_master
                                 WHERE state_code = @StateId AND is_active = TRUE
                                 ORDER BY name";
            return _db.QueryAsync<DistrictMaster>(sql, new { StateId = stateId });
        }

        public Task<DistrictMaster?> GetDistrictByIdAsync(long districtId)
        {
            const string sql = @"SELECT id AS DistrictId, state_code AS StateId, district_code AS DistrictCode,
                                        name AS DistrictName, is_active AS IsActive
                                 FROM districts_master
                                 WHERE district_code = @DistrictId";
            return _db.QueryFirstOrDefaultAsync<DistrictMaster>(sql, new { DistrictId = districtId });
        }

        public async Task<long> CreateDistrictAsync(DistrictMaster district)
        {
            const string sql = @"INSERT INTO districts_master (state_code, district_code, name, is_active)
                                 VALUES (@StateId, @DistrictCode, @DistrictName, @IsActive)
                                 RETURNING id";
            return await _db.ExecuteScalarAsync<long>(sql, district);
        }

        public Task<int> UpdateDistrictAsync(DistrictMaster district)
        {
            const string sql = @"UPDATE districts_master
                                 SET district_code = @DistrictCode,
                                     name = @DistrictName,
                                     is_active = @IsActive
                                 WHERE id = @DistrictId";
            return _db.ExecuteAsync(sql, district);
        }

        public Task<int> DeleteDistrictAsync(long districtId)
        {
            const string sql = @"DELETE FROM districts_master WHERE id = @DistrictId";
            return _db.ExecuteAsync(sql, new { DistrictId = districtId });
        }

        public Task<IEnumerable<BlockMaster>> GetBlocksByDistrictAsync(long districtId)
        {
            const string sql = @"SELECT bm.id AS BlockId, dm.id AS DistrictId, bm.block_code AS BlockCode,
                                        bm.name AS BlockName, bm.is_active AS IsActive
                                 FROM block_master bm
                                 INNER JOIN districts_master dm ON dm.district_code = bm.district_code
                                                               AND dm.state_code = bm.state_code
                                 WHERE bm.district_code = @DistrictId AND bm.is_active = TRUE
                                 ORDER BY bm.name";
            return _db.QueryAsync<BlockMaster>(sql, new { DistrictId = districtId });
        }

        public Task<BlockMaster?> GetBlockByIdAsync(long blockId)
        {
            const string sql = @"SELECT bm.id AS BlockId, dm.id AS DistrictId, bm.block_code AS BlockCode,
                                        bm.name AS BlockName, bm.is_active AS IsActive
                                 FROM block_master bm
                                 INNER JOIN districts_master dm ON dm.district_code = bm.district_code
                                                               AND dm.state_code = bm.state_code
                                 WHERE bm.block_code = @BlockId
                                 LIMIT 1";
            return _db.QueryFirstOrDefaultAsync<BlockMaster>(sql, new { BlockId = blockId });
        }

        public async Task<long> CreateBlockAsync(BlockMaster block)
        {
            const string sql = @"INSERT INTO block_master (district_code, block_code, name, state_code, is_active)
                                 SELECT @DistrictId, @BlockCode, @BlockName, dm.state_code, @IsActive
                                 FROM districts_master dm
                                 WHERE dm.district_code = @DistrictId
                                 LIMIT 1
                                 RETURNING id";
            return await _db.ExecuteScalarAsync<long>(sql, block);
        }

        public Task<int> UpdateBlockAsync(BlockMaster block)
        {
            const string sql = @"UPDATE block_master
                                 SET block_code = @BlockCode,
                                     name = @BlockName,
                                     is_active = @IsActive
                                 WHERE id = @BlockId";
            return _db.ExecuteAsync(sql, block);
        }

        public Task<int> DeleteBlockAsync(long blockId)
        {
            const string sql = @"DELETE FROM block_master WHERE id = @BlockId";
            return _db.ExecuteAsync(sql, new { BlockId = blockId });
        }


        // ── Division Methods ──────────────────────────────────────────────────

        public Task<IEnumerable<DivisionMaster>> GetDivisionsByStateCodeAsync(int stateCode)
        {
            const string sql = @"
                SELECT id AS Id, state_code AS StateCode, division_code AS DivisionCode,
                       name AS Name, hindi_name AS HindiName, is_active AS IsActive
                FROM division_master
                WHERE state_code = @StateCode AND is_active = TRUE
                ORDER BY name";
            return _db.QueryAsync<DivisionMaster>(sql, new { StateCode = stateCode });
        }

        public Task<DivisionMaster?> GetDivisionByIdAsync(long divisionId)
        {
            const string sql = @"
                SELECT id AS Id, state_code AS StateCode, division_code AS DivisionCode,
                       name AS Name, hindi_name AS HindiName, is_active AS IsActive
                FROM division_master WHERE id = @Id";
            return _db.QueryFirstOrDefaultAsync<DivisionMaster>(sql, new { Id = divisionId });
        }

        public async Task<long> CreateDivisionAsync(DivisionMaster division)
        {
            const string sql = @"
                INSERT INTO division_master (state_code, division_code, name, hindi_name, is_active)
                VALUES (@StateCode, @DivisionCode, @Name, @HindiName, @IsActive)
                RETURNING id";
            return await _db.ExecuteScalarAsync<long>(sql, division);
        }

        public Task<int> UpdateDivisionAsync(DivisionMaster division)
        {
            const string sql = @"
                UPDATE division_master
                SET state_code = @StateCode, division_code = @DivisionCode,
                    name = @Name, hindi_name = @HindiName, is_active = @IsActive
                WHERE id = @Id";
            return _db.ExecuteAsync(sql, division);
        }

        public Task<int> DeleteDivisionAsync(long divisionId)
        {
            const string sql = @"DELETE FROM division_master WHERE id = @Id";
            return _db.ExecuteAsync(sql, new { Id = divisionId });
        }

        /// <summary>Districts that belong to a given division (by division_master.id).</summary>
        public Task<IEnumerable<DistrictMaster>> GetDistrictsByDivisionAsync(long divisionId)
        {
            const string sql = @"
                SELECT dm.id AS DistrictId, dm.state_code AS StateId,
                       dm.district_code AS DistrictCode, dm.name AS DistrictName,
                       dm.is_active AS IsActive
                FROM districts_master dm
                INNER JOIN division_master dv ON dv.state_code = dm.state_code
                                              AND dv.division_code = dm.division_code
                WHERE dv.id = @DivisionId AND dm.is_active = TRUE
                ORDER BY dm.name";
            return _db.QueryAsync<DistrictMaster>(sql, new { DivisionId = divisionId });
        }

        // ── Circle Methods ────────────────────────────────────────────────────

        public Task<IEnumerable<CircleMaster>> GetCirclesByBlockAsync(int stateCode, int districtCode, int blockCode)
        {
            const string sql = @"
                SELECT id AS Id, state_code AS StateCode, district_code AS DistrictCode,
                       block_code AS BlockCode, circle_code AS CircleCode,
                       name AS Name, hindi_name AS HindiName, is_active AS IsActive
                FROM circle_master
                WHERE state_code = @StateCode AND district_code = @DistrictCode
                  AND block_code = @BlockCode AND is_active = TRUE
                ORDER BY name";
            return _db.QueryAsync<CircleMaster>(sql, new { StateCode = stateCode, DistrictCode = districtCode, BlockCode = blockCode });
        }

        public Task<CircleMaster?> GetCircleByIdAsync(long circleId)
        {
            const string sql = @"
                SELECT id AS Id, state_code AS StateCode, district_code AS DistrictCode,
                       block_code AS BlockCode, circle_code AS CircleCode,
                       name AS Name, hindi_name AS HindiName, is_active AS IsActive
                FROM circle_master WHERE id = @Id";
            return _db.QueryFirstOrDefaultAsync<CircleMaster>(sql, new { Id = circleId });
        }

        public async Task<long> CreateCircleAsync(CircleMaster circle)
        {
            const string sql = @"
                INSERT INTO circle_master (state_code, district_code, block_code, circle_code, name, hindi_name, is_active)
                VALUES (@StateCode, @DistrictCode, @BlockCode, @CircleCode, @Name, @HindiName, @IsActive)
                RETURNING id";
            return await _db.ExecuteScalarAsync<long>(sql, circle);
        }

        public Task<int> UpdateCircleAsync(CircleMaster circle)
        {
            const string sql = @"
                UPDATE circle_master
                SET state_code = @StateCode, district_code = @DistrictCode,
                    block_code = @BlockCode, circle_code = @CircleCode,
                    name = @Name, hindi_name = @HindiName, is_active = @IsActive
                WHERE id = @Id";
            return _db.ExecuteAsync(sql, circle);
        }

        public Task<int> DeleteCircleAsync(long circleId)
        {
            const string sql = @"DELETE FROM circle_master WHERE id = @Id";
            return _db.ExecuteAsync(sql, new { Id = circleId });
        }

        // ── Full-hierarchy flat fetches (used to build nested DTO in service) ─

        public Task<IEnumerable<DivisionMaster>> GetFullHierarchyDivisionsAsync(int stateCode)
            => GetDivisionsByStateCodeAsync(stateCode);

        public Task<IEnumerable<DistrictMaster>> GetDistrictsWithDivisionAsync(int stateCode)
        {
            const string sql = @"
                SELECT id AS DistrictId, state_code AS StateId,
                       district_code AS DistrictCode, name AS DistrictName,
                       COALESCE(division_code, 0) AS DivisionCode,
                       is_active AS IsActive
                FROM districts_master
                WHERE state_code = @StateCode AND is_active = TRUE
                ORDER BY name";
            return _db.QueryAsync<DistrictMaster>(sql, new { StateCode = stateCode });
        }

        public Task<IEnumerable<BlockMaster>> GetAllBlocksByStateAsync(int stateCode)
        {
            const string sql = @"
                SELECT bm.id AS Id, bm.id AS BlockId, dm.id AS DistrictId,
                       bm.block_code AS BlockCode, bm.name AS BlockName,
                       bm.district_code AS DistrictCode,
                       bm.is_active AS IsActive
                FROM block_master bm
                INNER JOIN districts_master dm ON dm.state_code = bm.state_code
                                               AND dm.district_code = bm.district_code
                WHERE bm.state_code = @StateCode AND bm.is_active = TRUE
                ORDER BY bm.name";
            return _db.QueryAsync<BlockMaster>(sql, new { StateCode = stateCode });
        }

        public Task<IEnumerable<CircleMaster>> GetAllCirclesByStateAsync(int stateCode)
        {
            const string sql = @"
                SELECT id AS Id, state_code AS StateCode, district_code AS DistrictCode,
                       block_code AS BlockCode, circle_code AS CircleCode,
                       name AS Name, hindi_name AS HindiName, is_active AS IsActive
                FROM circle_master
                WHERE state_code = @StateCode AND is_active = TRUE
                ORDER BY name";
            return _db.QueryAsync<CircleMaster>(sql, new { StateCode = stateCode });
        }

        public Task<User?> GetUserByIdForAssignmentAsync(Guid userId)
        {
            const string sql = @"SELECT id, state, division, district, block, circle FROM users WHERE id = @UserId";
            return _db.QueryFirstOrDefaultAsync<User>(sql, new { UserId = userId });
        }

        public async Task UpdateUserLocationsAsync(Guid userId, UserLocationAssignmentRequest request)
        {
            const string sql = @"UPDATE users
                SET state    = @State,
                    division = @Division,
                    district = @District,
                    block    = @Block,
                    circle   = @Circle
                WHERE id = @UserId";

            await _db.ExecuteAsync(sql, new
            {
                UserId   = userId,
                State    = request.StateCodes    ?? string.Empty,
                Division = request.DivisionCodes ?? string.Empty,
                District = request.DistrictCodes ?? string.Empty,
                Block    = request.BlockCodes    ?? string.Empty,
                Circle   = request.CircleCodes   ?? string.Empty,
            });
        }
    }
}
