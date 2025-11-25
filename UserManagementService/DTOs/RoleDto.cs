namespace UserManagementService.DTOs
{
    public class RoleDto
    {
        public required string Id { get; set; }
        public required string RoleName { get; set; }
        public string? RoleKey { get; set; }
        public string? Category { get; set; }
        public int HierarchyLevel { get; set; }
        public required string ScopeLevel { get; set; }
        public string? Description { get; set; }
    }
}
