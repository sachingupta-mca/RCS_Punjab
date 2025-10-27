namespace UserManagementService.Entities
{
    public class Permission
    {
        public Guid Id { get; set; }
        public string PermissionKey { get; set; }
        public string? Description { get; set; }
    }
}
