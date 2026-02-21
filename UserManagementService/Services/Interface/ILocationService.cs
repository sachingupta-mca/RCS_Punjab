using System.Collections.Generic;
using System.Threading.Tasks;
using UserManagementService.DTOs.Location;
using UserManagementService.DTOs.User;

namespace UserManagementService.Services.Interface
{
    public interface ILocationService
    {
        Task<LocationHierarchyDto?> GetStateHierarchyAsync(string stateCode);
        Task<IEnumerable<StateDto>> GetStatesAsync();
        Task<StateDto?> GetStateByIdAsync(long stateId);
        Task<StateDto> CreateStateAsync(StateUpsertRequest request);
        Task<StateDto?> UpdateStateAsync(long stateId, StateUpsertRequest request);
        Task<bool> DeleteStateAsync(long stateId);

        // Districts
        Task<IEnumerable<DistrictDto>> GetDistrictsByStateAsync(long stateId);
        Task<DistrictDto> CreateDistrictAsync(long stateId, DistrictUpsertRequest request);
        Task<DistrictDto?> UpdateDistrictAsync(long districtId, DistrictUpsertRequest request);
        Task<bool> DeleteDistrictAsync(long districtId);

        // Blocks
        Task<IEnumerable<BlockDto>> GetBlocksByDistrictAsync(long districtId);
        Task<BlockDto> CreateBlockAsync(long districtId, BlockUpsertRequest request);
        Task<BlockDto?> UpdateBlockAsync(long blockId, BlockUpsertRequest request);
        Task<bool> DeleteBlockAsync(long blockId);

        // Divisions
        Task<IEnumerable<FullDivisionDto>> GetDivisionsByStateCodeAsync(int stateCode);
        Task<IEnumerable<FullDistrictDto>> GetDistrictsByDivisionAsync(long divisionId);
        Task<FullDivisionDto?> GetDivisionByIdAsync(long divisionId);
        Task<FullDivisionDto> CreateDivisionAsync(DivisionUpsertRequest request);
        Task<FullDivisionDto?> UpdateDivisionAsync(long divisionId, DivisionUpsertRequest request);
        Task<bool> DeleteDivisionAsync(long divisionId);

        // Circles
        Task<IEnumerable<LocationCircleDto>> GetCirclesByBlockAsync(int stateCode, int districtCode, int blockCode);
        Task<LocationCircleDto?> GetCircleByIdAsync(long circleId);
        Task<LocationCircleDto> CreateCircleAsync(CircleUpsertRequest request);
        Task<LocationCircleDto?> UpdateCircleAsync(long circleId, CircleUpsertRequest request);
        Task<bool> DeleteCircleAsync(long circleId);

        // Full hierarchy (State → Division → District → Block → Circle)
        Task<FullLocationHierarchyDto?> GetFullHierarchyAsync(int stateCode);

        // User location assignments (stored as comma-separated codes in users table columns)
        Task<UserLocationAssignmentResponse> GetUserAssignmentsAsync(Guid userId);
        Task<UserLocationAssignmentResponse> SaveUserAssignmentsAsync(Guid userId, UserLocationAssignmentRequest request);
    }
}
