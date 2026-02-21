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
        public bool IsActive { get; set; }

        // Comma-separated location codes stored directly on the user row
        // e.g. Division = "1,3"  District = "104,109"  Block = "700"  Circle = "12"
        public string State { get; set; } = string.Empty;
        public string Division { get; set; } = string.Empty;
        public string District { get; set; } = string.Empty;
        public string Block { get; set; } = string.Empty;
        public string Circle { get; set; } = string.Empty;
        public string? RolesString { get; set; }
    }
}
