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

        [HttpGet("states")]
        public async Task<IActionResult> GetStates()
        {
            var states = await _locationService.GetStatesAsync();
            return Ok(states);
        }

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

        [Authorize(Policy = AppPermissions.LocationCreateState)]
        [HttpPost("states")]
        public async Task<IActionResult> CreateState([FromBody] StateUpsertRequest request)
        {
            var state = await _locationService.CreateStateAsync(request);
            return CreatedAtAction(nameof(GetState), new { stateId = state.StateId }, state);
        }

        [Authorize(Policy = AppPermissions.LocationUpdateState)]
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

        [Authorize(Policy = AppPermissions.LocationDeleteState)]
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

        // [Authorize(Policy = AppPermissions.LocationViewDistricts)]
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

        [Authorize(Policy = AppPermissions.LocationCreateDistrict)]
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

        [Authorize(Policy = AppPermissions.LocationUpdateDistrict)]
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

        [Authorize(Policy = AppPermissions.LocationDeleteDistrict)]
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

        // [Authorize(Policy = AppPermissions.LocationViewBlocks)]
        [HttpGet("districts/{districtId:long}/blocks")]
        public async Task<IActionResult> GetBlocks(long districtId)
        {
            try
            {
                var blocks = await _locationService.GetBlocksByDistrictAsync(districtId);
                return Ok(blocks);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize(Policy = AppPermissions.LocationCreateBlock)]
        [HttpPost("districts/{districtId:long}/blocks")]
        public async Task<IActionResult> CreateBlock(long districtId, [FromBody] BlockUpsertRequest request)
        {
            try
            {
                var block = await _locationService.CreateBlockAsync(districtId, request);
                return CreatedAtAction(nameof(GetBlocks), new { districtId }, block);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [Authorize(Policy = AppPermissions.LocationUpdateBlock)]
        [HttpPut("blocks/{blockId:long}")]
        public async Task<IActionResult> UpdateBlock(long blockId, [FromBody] BlockUpsertRequest request)
        {
            var block = await _locationService.UpdateBlockAsync(blockId, request);
            if (block == null)
            {
                return NotFound($"Block with id '{blockId}' was not found.");
            }

            return Ok(block);
        }

        [Authorize(Policy = AppPermissions.LocationDeleteBlock)]
        [HttpDelete("blocks/{blockId:long}")]
        public async Task<IActionResult> DeleteBlock(long blockId)
        {
            var deleted = await _locationService.DeleteBlockAsync(blockId);
            if (!deleted)
            {
                return NotFound($"Block with id '{blockId}' was not found.");
            }

            return NoContent();
        }

        // ── Division Endpoints ────────────────────────────────────────────────

        [HttpGet("states/{stateCode:int}/divisions")]
        public async Task<IActionResult> GetDivisions(int stateCode)
        {
            var divisions = await _locationService.GetDivisionsByStateCodeAsync(stateCode);
            return Ok(divisions);
        }

        [HttpGet("divisions/{divisionId:long}")]
        public async Task<IActionResult> GetDivision(long divisionId)
        {
            var division = await _locationService.GetDivisionByIdAsync(divisionId);
            if (division == null) return NotFound();
            return Ok(division);
        }

        [HttpGet("divisions/{divisionId:long}/districts")]
        public async Task<IActionResult> GetDistrictsByDivision(long divisionId)
        {
            var districts = await _locationService.GetDistrictsByDivisionAsync(divisionId);
            return Ok(districts);
        }

        [HttpPost("divisions")]
        public async Task<IActionResult> CreateDivision([FromBody] DivisionUpsertRequest request)
        {
            var division = await _locationService.CreateDivisionAsync(request);
            return CreatedAtAction(nameof(GetDivision), new { divisionId = division.Id }, division);
        }

        [HttpPut("divisions/{divisionId:long}")]
        public async Task<IActionResult> UpdateDivision(long divisionId, [FromBody] DivisionUpsertRequest request)
        {
            var division = await _locationService.UpdateDivisionAsync(divisionId, request);
            if (division == null) return NotFound();
            return Ok(division);
        }

        [HttpDelete("divisions/{divisionId:long}")]
        public async Task<IActionResult> DeleteDivision(long divisionId)
        {
            var deleted = await _locationService.DeleteDivisionAsync(divisionId);
            if (!deleted) return NotFound();
            return NoContent();
        }

        // ── Circle Endpoints ──────────────────────────────────────────────────

        [HttpGet("circles/{circleId:long}")]
        public async Task<IActionResult> GetCircle(long circleId)
        {
            var circle = await _locationService.GetCircleByIdAsync(circleId);
            if (circle == null) return NotFound();
            return Ok(circle);
        }

        /// <summary>
        /// GET /api/locations/circles?stateCode=3&amp;districtCode=104&amp;blockCode=700
        /// </summary>
        [HttpGet("circles")]
        public async Task<IActionResult> GetCirclesByBlock(
            [FromQuery] int stateCode,
            [FromQuery] int districtCode,
            [FromQuery] int blockCode)
        {
            var circles = await _locationService.GetCirclesByBlockAsync(stateCode, districtCode, blockCode);
            return Ok(circles);
        }

        [HttpPost("circles")]
        public async Task<IActionResult> CreateCircle([FromBody] CircleUpsertRequest request)
        {
            var circle = await _locationService.CreateCircleAsync(request);
            return CreatedAtAction(nameof(GetCircle), new { circleId = circle.Id }, circle);
        }

        [HttpPut("circles/{circleId:long}")]
        public async Task<IActionResult> UpdateCircle(long circleId, [FromBody] CircleUpsertRequest request)
        {
            var circle = await _locationService.UpdateCircleAsync(circleId, request);
            if (circle == null) return NotFound();
            return Ok(circle);
        }

        [HttpDelete("circles/{circleId:long}")]
        public async Task<IActionResult> DeleteCircle(long circleId)
        {
            var deleted = await _locationService.DeleteCircleAsync(circleId);
            if (!deleted) return NotFound();
            return NoContent();
        }

        // ── Full Hierarchy Endpoint ───────────────────────────────────────────

        /// <summary>
        /// GET /api/locations/full-hierarchy/3
        /// Returns the full nested State → Division → District → Block → Circle tree.
        /// Used by the Angular frontend cascade selects.
        /// </summary>
        [HttpGet("full-hierarchy/{stateCode:int}")]
        public async Task<IActionResult> GetFullHierarchy(int stateCode)
        {
            var hierarchy = await _locationService.GetFullHierarchyAsync(stateCode);
            if (hierarchy == null)
                return NotFound($"No hierarchy found for state code '{stateCode}'.");
            return Ok(hierarchy);
        }
    }
}
