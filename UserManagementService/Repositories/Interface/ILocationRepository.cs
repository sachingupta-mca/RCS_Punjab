using System.Collections.Generic;
using System.Threading.Tasks;
using UserManagementService.DTOs.User;
using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface ILocationRepository
    {
        Task<IEnumerable<LocationHierarchyRow>> GetHierarchyByStateCodeAsync(string stateCode);
        Task<IEnumerable<StateMaster>> GetStatesAsync();
        Task<StateMaster?> GetStateByIdAsync(long stateId);
        Task<long> CreateStateAsync(StateMaster state);
        Task<int> UpdateStateAsync(StateMaster state);
        Task<int> DeleteStateAsync(long stateId);

        // Districts
        Task<IEnumerable<DistrictMaster>> GetDistrictsByStateAsync(long stateId);
        Task<IEnumerable<DistrictMaster>> GetDistrictsByDivisionAsync(long divisionId);
        Task<DistrictMaster?> GetDistrictByIdAsync(long districtId);
        Task<long> CreateDistrictAsync(DistrictMaster district);
        Task<int> UpdateDistrictAsync(DistrictMaster district);
        Task<int> DeleteDistrictAsync(long districtId);

        // Blocks
        Task<IEnumerable<BlockMaster>> GetBlocksByDistrictAsync(long districtId);
        Task<BlockMaster?> GetBlockByIdAsync(long BlockId);
        Task<long> CreateBlockAsync(BlockMaster Block);
        Task<int> UpdateBlockAsync(BlockMaster Block);
        Task<int> DeleteBlockAsync(long BlockId);

        // Divisions
        Task<IEnumerable<DivisionMaster>> GetDivisionsByStateCodeAsync(int stateCode);
        Task<DivisionMaster?> GetDivisionByIdAsync(long divisionId);
        Task<long> CreateDivisionAsync(DivisionMaster division);
        Task<int> UpdateDivisionAsync(DivisionMaster division);
        Task<int> DeleteDivisionAsync(long divisionId);

        // Circles
        Task<IEnumerable<CircleMaster>> GetCirclesByBlockAsync(int stateCode, int districtCode, int blockCode);
        Task<CircleMaster?> GetCircleByIdAsync(long circleId);
        Task<long> CreateCircleAsync(CircleMaster circle);
        Task<int> UpdateCircleAsync(CircleMaster circle);
        Task<int> DeleteCircleAsync(long circleId);

        // Full hierarchy
        Task<IEnumerable<DivisionMaster>> GetFullHierarchyDivisionsAsync(int stateCode);
        Task<IEnumerable<DistrictMaster>> GetDistrictsWithDivisionAsync(int stateCode);
        Task<IEnumerable<BlockMaster>> GetAllBlocksByStateAsync(int stateCode);
        Task<IEnumerable<CircleMaster>> GetAllCirclesByStateAsync(int stateCode);

        // User location columns (comma-separated)
        Task<User?> GetUserByIdForAssignmentAsync(Guid userId);
        Task UpdateUserLocationsAsync(Guid userId, UserLocationAssignmentRequest request);
    }
}
