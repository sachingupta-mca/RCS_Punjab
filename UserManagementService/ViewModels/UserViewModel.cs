namespace UserManagementService.ViewModels
{
    public class UserViewModel
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Email { get; set; }
        public string? Mobile { get; set; }
        public string? UserType { get; set; }
        public required string Country { get; set; }
        public required string State { get; set; }
        public string? District { get; set; }
        public string? Tehsil { get; set; }
        public string? Circle { get; set; }
    }
}
