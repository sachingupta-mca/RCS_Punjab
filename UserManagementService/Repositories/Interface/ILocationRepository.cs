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

        Task<IEnumerable<TehsilMaster>> GetTehsilsByDistrictAsync(long districtId);
        Task<TehsilMaster?> GetTehsilByIdAsync(long tehsilId);
        Task<long> CreateTehsilAsync(TehsilMaster tehsil);
        Task<int> UpdateTehsilAsync(TehsilMaster tehsil);
        Task<int> DeleteTehsilAsync(long tehsilId);

        Task<IEnumerable<CircleMaster>> GetCirclesByTehsilAsync(long tehsilId);
        Task<CircleMaster?> GetCircleByIdAsync(long circleId);
        Task<long> CreateCircleAsync(CircleMaster circle);
        Task<int> UpdateCircleAsync(CircleMaster circle);
        Task<int> DeleteCircleAsync(long circleId);
    }
}
