namespace UserManagementService.Entities
{
    public class CircleMaster
    {
        public long CircleId { get; set; }
        public long TehsilId { get; set; }
        public string CircleCode { get; set; } = string.Empty;
        public string CircleName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
