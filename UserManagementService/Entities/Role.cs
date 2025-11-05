namespace UserManagementService.Entities
{
    public class Role
    {
        public int Id { get; set; }
        public required string RoleName { get; set; }
        public required string RoleKey { get; set; }
        public required string Category { get; set; }
        public int HierarchyLevel { get; set; }
        public required string ScopeLevel { get; set; }
        public string? Description { get; set; }
    }
}
