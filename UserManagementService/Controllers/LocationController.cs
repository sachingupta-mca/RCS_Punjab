using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using UserManagementService.DTOs.Location;
using UserManagementService.Services.Interface;

namespace UserManagementService.Controllers
{
    // [Authorize]
    [ApiController]
    [Route("api/locations")]
    public class LocationController : ControllerBase
    {
        private readonly ILocationService _locationService;

        public LocationController(ILocationService locationService)
        {
            _locationService = locationService;
        }

        // [Authorize(Policy = AppPermissions.ViewLocations)]
        [HttpGet("hierarchy/{stateCode}")]
        public async Task<IActionResult> GetStateHierarchy(string stateCode)
        {
            var hierarchy = await _locationService.GetStateHierarchyAsync(stateCode);

            if (hierarchy == null)
            {
                return NotFound($"No location hierarchy found for state code '{stateCode}'.");
            }

            return Ok(hierarchy);
        }

        // [Authorize(Policy = AppPermissions.ViewLocations)]
        [HttpGet("states")]
        public async Task<IActionResult> GetStates()
        {
            var states = await _locationService.GetStatesAsync();
            return Ok(states);
        }

        // [Authorize(Policy = AppPermissions.ViewLocations)]
        [HttpGet("states/{stateId:long}")]
        public async Task<IActionResult> GetState(long stateId)
        {
            var state = await _locationService.GetStateByIdAsync(stateId);
            if (state == null)
            {
                return NotFound($"State with id '{stateId}' was not found.");
            }

            return Ok(state);
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpPost("states")]
        public async Task<IActionResult> CreateState([FromBody] StateUpsertRequest request)
        {
            var state = await _locationService.CreateStateAsync(request);
            return CreatedAtAction(nameof(GetState), new { stateId = state.StateId }, state);
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpPut("states/{stateId:long}")]
        public async Task<IActionResult> UpdateState(long stateId, [FromBody] StateUpsertRequest request)
        {
            var state = await _locationService.UpdateStateAsync(stateId, request);
            if (state == null)
            {
                return NotFound($"State with id '{stateId}' was not found.");
            }

            return Ok(state);
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpDelete("states/{stateId:long}")]
        public async Task<IActionResult> DeleteState(long stateId)
        {
            var deleted = await _locationService.DeleteStateAsync(stateId);
            if (!deleted)
            {
                return NotFound($"State with id '{stateId}' was not found.");
            }

            return NoContent();
        }

        // [Authorize(Policy = AppPermissions.ViewLocations)]
        [HttpGet("states/{stateId:long}/districts")]
        public async Task<IActionResult> GetDistricts(long stateId)
        {
            try
            {
                var districts = await _locationService.GetDistrictsByStateAsync(stateId);
                return Ok(districts);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpPost("states/{stateId:long}/districts")]
        public async Task<IActionResult> CreateDistrict(long stateId, [FromBody] DistrictUpsertRequest request)
        {
            try
            {
                var district = await _locationService.CreateDistrictAsync(stateId, request);
                return CreatedAtAction(nameof(GetDistricts), new { stateId }, district);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpPut("districts/{districtId:long}")]
        public async Task<IActionResult> UpdateDistrict(long districtId, [FromBody] DistrictUpsertRequest request)
        {
            var district = await _locationService.UpdateDistrictAsync(districtId, request);
            if (district == null)
            {
                return NotFound($"District with id '{districtId}' was not found.");
            }

            return Ok(district);
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpDelete("districts/{districtId:long}")]
        public async Task<IActionResult> DeleteDistrict(long districtId)
        {
            var deleted = await _locationService.DeleteDistrictAsync(districtId);
            if (!deleted)
            {
                return NotFound($"District with id '{districtId}' was not found.");
            }

            return NoContent();
        }

        // [Authorize(Policy = AppPermissions.ViewLocations)]
        [HttpGet("districts/{districtId:long}/tehsils")]
        public async Task<IActionResult> GetTehsils(long districtId)
        {
            try
            {
                var tehsils = await _locationService.GetTehsilsByDistrictAsync(districtId);
                return Ok(tehsils);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpPost("districts/{districtId:long}/tehsils")]
        public async Task<IActionResult> CreateTehsil(long districtId, [FromBody] TehsilUpsertRequest request)
        {
            try
            {
                var tehsil = await _locationService.CreateTehsilAsync(districtId, request);
                return CreatedAtAction(nameof(GetTehsils), new { districtId }, tehsil);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpPut("tehsils/{tehsilId:long}")]
        public async Task<IActionResult> UpdateTehsil(long tehsilId, [FromBody] TehsilUpsertRequest request)
        {
            var tehsil = await _locationService.UpdateTehsilAsync(tehsilId, request);
            if (tehsil == null)
            {
                return NotFound($"Tehsil with id '{tehsilId}' was not found.");
            }

            return Ok(tehsil);
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpDelete("tehsils/{tehsilId:long}")]
        public async Task<IActionResult> DeleteTehsil(long tehsilId)
        {
            var deleted = await _locationService.DeleteTehsilAsync(tehsilId);
            if (!deleted)
            {
                return NotFound($"Tehsil with id '{tehsilId}' was not found.");
            }

            return NoContent();
        }

        // [Authorize(Policy = AppPermissions.ViewLocations)]
        [HttpGet("tehsils/{tehsilId:long}/circles")]
        public async Task<IActionResult> GetCircles(long tehsilId)
        {
            try
            {
                var circles = await _locationService.GetCirclesByTehsilAsync(tehsilId);
                return Ok(circles);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpPost("tehsils/{tehsilId:long}/circles")]
        public async Task<IActionResult> CreateCircle(long tehsilId, [FromBody] CircleUpsertRequest request)
        {
            try
            {
                var circle = await _locationService.CreateCircleAsync(tehsilId, request);
                return CreatedAtAction(nameof(GetCircles), new { tehsilId }, circle);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpPut("circles/{circleId:long}")]
        public async Task<IActionResult> UpdateCircle(long circleId, [FromBody] CircleUpsertRequest request)
        {
            var circle = await _locationService.UpdateCircleAsync(circleId, request);
            if (circle == null)
            {
                return NotFound($"Circle with id '{circleId}' was not found.");
            }

            return Ok(circle);
        }

        [Authorize(Policy = AppPermissions.UserManagementManageLocations)]
        [HttpDelete("circles/{circleId:long}")]
        public async Task<IActionResult> DeleteCircle(long circleId)
        {
            var deleted = await _locationService.DeleteCircleAsync(circleId);
            if (!deleted)
            {
                return NotFound($"Circle with id '{circleId}' was not found.");
            }

            return NoContent();
        }
    }
}
