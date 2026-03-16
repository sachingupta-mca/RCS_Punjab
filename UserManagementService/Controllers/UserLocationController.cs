using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserManagementService.DTOs.User;
using UserManagementService.Services.Interface;

namespace UserManagementService.Controllers
{
    /// <summary>
    /// Manages geographic location assignments for a specific user.
    /// Storage: comma-separated codes stored directly in users table columns
    ///   (state, division, district, block, circle)
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/users/{userId:guid}/locations")]
    public class UserLocationController : ControllerBase
    {
        private readonly ILocationService _locationService;

        public UserLocationController(ILocationService locationService)
        {
            _locationService = locationService;
        }

        /// <summary>
        /// GET api/users/{userId}/locations
        /// Returns the user's location assignments as comma-separated codes.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAssignments(Guid userId)
        {
            var result = await _locationService.GetUserAssignmentsAsync(userId);
            return Ok(result);
        }

        /// <summary>
        /// PUT api/users/{userId}/locations
        /// Saves the user's location assignments as comma-separated codes.
        /// Example body:
        /// {
        ///   "divisionCodes": "1,3",
        ///   "districtCodes": "104,109",
        ///   "blockCodes":    "700",
        ///   "circleCodes":   ""
        /// }
        /// </summary>
        [HttpPut]
        public async Task<IActionResult> SaveAssignments(Guid userId, [FromBody] UserLocationAssignmentRequest request)
        {
            var result = await _locationService.SaveUserAssignmentsAsync(userId, request);
            return Ok(result);
        }
    }
}
