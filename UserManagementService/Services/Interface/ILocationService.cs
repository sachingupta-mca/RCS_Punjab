using System.Collections.Generic;
using System.Threading.Tasks;
using UserManagementService.DTOs.Location;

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

        Task<IEnumerable<DistrictDto>> GetDistrictsByStateAsync(long stateId);
        Task<DistrictDto> CreateDistrictAsync(long stateId, DistrictUpsertRequest request);
        Task<DistrictDto?> UpdateDistrictAsync(long districtId, DistrictUpsertRequest request);
        Task<bool> DeleteDistrictAsync(long districtId);

        Task<IEnumerable<BlockDto>> GetBlocksByDistrictAsync(long districtId);
        Task<BlockDto> CreateBlockAsync(long districtId, BlockUpsertRequest request);
        Task<BlockDto?> UpdateBlockAsync(long blockId, BlockUpsertRequest request);
        Task<bool> DeleteBlockAsync(long blockId);


    }
}
