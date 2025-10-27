namespace UserManagementService.DTOs
{
    public class RegisterDto
    {
        public string MobileNumber { get; set; }
        public string Name { get; set; }
        public string? AadhaarNumber { get; set; }
        public required string Channel { get; set; }
        public string Email { get; set; }
        public string MobileOtp { get; set; }
        public string EmailOtp { get; set; }
        public string Locality { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }
    }
}
