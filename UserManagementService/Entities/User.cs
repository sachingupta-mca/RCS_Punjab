namespace UserManagementService.Entities
{
    public class User
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Email { get; set; }
        public string? Mobile { get; set; }
        public required string Password { get; set; }
        public required string AadhaarNumber { get; set; }
        public required string IPAddress { get; set; }
        public required string Country { get; set; }
        public required string State { get; set; }
        public required string District { get; set; }
        public required string Block { get; set; }
        public bool IsActive { get; set; }
    }
}
