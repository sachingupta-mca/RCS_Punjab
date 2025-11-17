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

        Task<IEnumerable<TehsilDto>> GetTehsilsByDistrictAsync(long districtId);
        Task<TehsilDto> CreateTehsilAsync(long districtId, TehsilUpsertRequest request);
        Task<TehsilDto?> UpdateTehsilAsync(long tehsilId, TehsilUpsertRequest request);
        Task<bool> DeleteTehsilAsync(long tehsilId);

        Task<IEnumerable<CircleDto>> GetCirclesByTehsilAsync(long tehsilId);
        Task<CircleDto> CreateCircleAsync(long tehsilId, CircleUpsertRequest request);
        Task<CircleDto?> UpdateCircleAsync(long circleId, CircleUpsertRequest request);
        Task<bool> DeleteCircleAsync(long circleId);
    }
}
