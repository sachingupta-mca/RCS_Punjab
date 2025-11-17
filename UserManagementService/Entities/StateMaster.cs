namespace UserManagementService.Entities
{
    public class StateMaster
    {
        public long StateId { get; set; }
        public string StateCode { get; set; } = string.Empty;
        public string StateName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
