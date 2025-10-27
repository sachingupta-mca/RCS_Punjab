namespace UserManagementService.DTOs
{
    public class PermissionDto
    {
        public Guid Id { get; set; }
        public required string PermissionKey { get; set; }
        public string? Description { get; set; }
    }
}
