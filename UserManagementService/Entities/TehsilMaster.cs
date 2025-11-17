namespace UserManagementService.Entities
{
    public class TehsilMaster
    {
        public long TehsilId { get; set; }
        public long DistrictId { get; set; }
        public int TehsilCode { get; set; }
        public string TehsilName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
