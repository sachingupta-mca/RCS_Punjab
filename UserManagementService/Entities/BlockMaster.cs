namespace UserManagementService.Entities
{
    public class BlockMaster
    {
        public long BlockId { get; set; }
        public long DistrictId { get; set; }
        public int DistrictCode { get; set; }   // FK → districts_master.district_code
        public int BlockCode { get; set; }
        public string BlockName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
