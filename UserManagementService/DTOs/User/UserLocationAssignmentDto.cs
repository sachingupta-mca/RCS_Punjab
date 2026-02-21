namespace UserManagementService.DTOs.User
{
    /// <summary>
    /// Location assignment stored as comma-separated codes directly in the users table.
    /// e.g. DivisionCodes = "1,3"  DistrictCodes = "104,109"  etc.
    /// </summary>
    public class UserLocationAssignmentRequest
    {
        public string StateCodes { get; set; } = string.Empty;
        public string DivisionCodes { get; set; } = string.Empty;
        public string DistrictCodes { get; set; } = string.Empty;
        public string BlockCodes { get; set; } = string.Empty;
        public string CircleCodes { get; set; } = string.Empty;
    }

    public class UserLocationAssignmentResponse
    {
        public Guid UserId { get; set; }
        public string StateCodes { get; set; } = string.Empty;
        public string DivisionCodes { get; set; } = string.Empty;
        public string DistrictCodes { get; set; } = string.Empty;
        public string BlockCodes { get; set; } = string.Empty;
        public string CircleCodes { get; set; } = string.Empty;
    }
}
