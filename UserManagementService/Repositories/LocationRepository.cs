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
                    s.state_id AS StateId,
                    s.state_code AS StateCode,
                    s.state_name AS StateName,
                    d.district_id AS DistrictId,
                    d.district_code AS DistrictCode,
                    d.district_name AS DistrictName,
                    b.tehsil_id AS TehsilId,
                    b.tehsil_code AS TehsilCode,
                    b.tehsil_name AS TehsilName,
                    c.circle_id AS CircleId,
                    c.circle_code AS CircleCode,
                    c.circle_name AS CircleName
                FROM states_master s
                LEFT JOIN districts_master d ON d.state_id = s.state_id AND d.is_active = TRUE
                LEFT JOIN tehsil_master b ON b.district_id = d.district_id AND b.is_active = TRUE
                LEFT JOIN circles_master c ON c.tehsil_id = b.tehsil_id AND c.is_active = TRUE
                WHERE s.is_active = TRUE
                  AND LOWER(s.state_code) = LOWER(@StateCode)
                ORDER BY d.district_name, b.tehsil_name, c.circle_name";

            return await _db.QueryAsync<LocationHierarchyRow>(sql, new { StateCode = stateCode });
        }

        public Task<IEnumerable<StateMaster>> GetStatesAsync()
        {
            const string sql = @"SELECT state_id AS StateId, state_code AS StateCode, state_name AS StateName, is_active AS IsActive
                                 FROM states_master
                                 ORDER BY state_name";
            return _db.QueryAsync<StateMaster>(sql);
        }

        public Task<StateMaster?> GetStateByIdAsync(long stateId)
        {
            const string sql = @"SELECT state_id AS StateId, state_code AS StateCode, state_name AS StateName, is_active AS IsActive
                                 FROM states_master WHERE state_id = @StateId";
            return _db.QueryFirstOrDefaultAsync<StateMaster>(sql, new { StateId = stateId });
        }

        public async Task<long> CreateStateAsync(StateMaster state)
        {
            const string sql = @"INSERT INTO states_master (state_code, state_name, is_active)
                                 VALUES (@StateCode, @StateName, @IsActive)
                                 RETURNING state_id";
            return await _db.ExecuteScalarAsync<long>(sql, state);
        }

        public Task<int> UpdateStateAsync(StateMaster state)
        {
            const string sql = @"UPDATE states_master
                                 SET state_code = @StateCode,
                                     state_name = @StateName,
                                     is_active = @IsActive
                                 WHERE state_id = @StateId";
            return _db.ExecuteAsync(sql, state);
        }

        public Task<int> DeleteStateAsync(long stateId)
        {
            const string sql = @"DELETE FROM states_master WHERE state_id = @StateId";
            return _db.ExecuteAsync(sql, new { StateId = stateId });
        }

        public Task<IEnumerable<DistrictMaster>> GetDistrictsByStateAsync(long stateId)
        {
            const string sql = @"SELECT district_id AS DistrictId, state_id AS StateId, district_code AS DistrictCode,
                                        district_name AS DistrictName, is_active AS IsActive
                                 FROM districts_master
                                 WHERE state_id = @StateId
                                 ORDER BY district_name";
            return _db.QueryAsync<DistrictMaster>(sql, new { StateId = stateId });
        }

        public Task<DistrictMaster?> GetDistrictByIdAsync(long districtId)
        {
            const string sql = @"SELECT district_id AS DistrictId, state_id AS StateId, district_code AS DistrictCode,
                                        district_name AS DistrictName, is_active AS IsActive
                                 FROM districts_master
                                 WHERE district_id = @DistrictId";
            return _db.QueryFirstOrDefaultAsync<DistrictMaster>(sql, new { DistrictId = districtId });
        }

        public async Task<long> CreateDistrictAsync(DistrictMaster district)
        {
            const string sql = @"INSERT INTO districts_master (state_id, district_code, district_name, is_active)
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

        public Task<IEnumerable<TehsilMaster>> GetTehsilsByDistrictAsync(long districtId)
        {
            const string sql = @"SELECT tehsil_id AS TehsilId, district_id AS DistrictId, tehsil_code AS TehsilCode,
                                        tehsil_name AS TehsilName, is_active AS IsActive
                                 FROM tehsil_master
                                 WHERE district_id = @DistrictId
                                 ORDER BY tehsil_name";
            return _db.QueryAsync<TehsilMaster>(sql, new { DistrictId = districtId });
        }

        public Task<TehsilMaster?> GetTehsilByIdAsync(long tehsilId)
        {
            const string sql = @"SELECT tehsil_id AS TehsilId, district_id AS DistrictId, tehsil_code AS TehsilCode,
                                        tehsil_name AS TehsilName, is_active AS IsActive
                                 FROM tehsil_master
                                 WHERE tehsil_id = @TehsilId";
            return _db.QueryFirstOrDefaultAsync<TehsilMaster>(sql, new { TehsilId = tehsilId });
        }

        public async Task<long> CreateTehsilAsync(TehsilMaster tehsil)
        {
            const string sql = @"INSERT INTO tehsil_master (district_id, tehsil_code, tehsil_name, is_active)
                                 VALUES (@DistrictId, @TehsilCode, @TehsilName, @IsActive)
                                 RETURNING tehsil_id";
            return await _db.ExecuteScalarAsync<long>(sql, tehsil);
        }

        public Task<int> UpdateTehsilAsync(TehsilMaster tehsil)
        {
            const string sql = @"UPDATE tehsil_master
                                 SET tehsil_code = @TehsilCode,
                                     tehsil_name = @TehsilName,
                                     is_active = @IsActive
                                 WHERE tehsil_id = @TehsilId";
            return _db.ExecuteAsync(sql, tehsil);
        }

        public Task<int> DeleteTehsilAsync(long tehsilId)
        {
            const string sql = @"DELETE FROM tehsil_master WHERE tehsil_id = @TehsilId";
            return _db.ExecuteAsync(sql, new { TehsilId = tehsilId });
        }

        public Task<IEnumerable<CircleMaster>> GetCirclesByTehsilAsync(long tehsilId)
        {
            const string sql = @"SELECT circle_id AS CircleId, tehsil_id AS TehsilId, circle_code AS CircleCode,
                                        circle_name AS CircleName, is_active AS IsActive
                                 FROM circles_master
                                 WHERE tehsil_id = @TehsilId
                                 ORDER BY circle_name";
            return _db.QueryAsync<CircleMaster>(sql, new { TehsilId = tehsilId });
        }

        public Task<CircleMaster?> GetCircleByIdAsync(long circleId)
        {
            const string sql = @"SELECT circle_id AS CircleId, tehsil_id AS TehsilId, circle_code AS CircleCode,
                                        circle_name AS CircleName, is_active AS IsActive
                                 FROM circles_master
                                 WHERE circle_id = @CircleId";
            return _db.QueryFirstOrDefaultAsync<CircleMaster>(sql, new { CircleId = circleId });
        }

        public async Task<long> CreateCircleAsync(CircleMaster circle)
        {
            const string sql = @"INSERT INTO circles_master (tehsil_id, circle_code, circle_name, is_active)
                                 VALUES (@TehsilId, @CircleCode, @CircleName, @IsActive)
                                 RETURNING circle_id";
            return await _db.ExecuteScalarAsync<long>(sql, circle);
        }

        public Task<int> UpdateCircleAsync(CircleMaster circle)
        {
            const string sql = @"UPDATE circles_master
                                 SET circle_code = @CircleCode,
                                     circle_name = @CircleName,
                                     is_active = @IsActive
                                 WHERE circle_id = @CircleId";
            return _db.ExecuteAsync(sql, circle);
        }

        public Task<int> DeleteCircleAsync(long circleId)
        {
            const string sql = @"DELETE FROM circles_master WHERE circle_id = @CircleId";
            return _db.ExecuteAsync(sql, new { CircleId = circleId });
        }
    }
}
