namespace UserManagementService.ViewModels
{
    public class UserViewModel
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Email { get; set; }
        public string? Mobile { get; set; }
        public string? UserType { get; set; }
        public string? Locality { get; set; }
        public required string City { get; set; }
        public required string State { get; set; }
        public required string Country { get; set; }
    }
}
