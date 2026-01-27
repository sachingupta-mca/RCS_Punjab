using System.Collections.Generic;
using System.Threading.Tasks;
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

        Task<IEnumerable<DistrictMaster>> GetDistrictsByStateAsync(long stateId);
        Task<DistrictMaster?> GetDistrictByIdAsync(long districtId);
        Task<long> CreateDistrictAsync(DistrictMaster district);
        Task<int> UpdateDistrictAsync(DistrictMaster district);
        Task<int> DeleteDistrictAsync(long districtId);

        Task<IEnumerable<BlockMaster>> GetBlocksByDistrictAsync(long districtId);
        Task<BlockMaster?> GetBlockByIdAsync(long BlockId);
        Task<long> CreateBlockAsync(BlockMaster Block);
        Task<int> UpdateBlockAsync(BlockMaster Block);
        Task<int> DeleteBlockAsync(long BlockId);


    }
}
