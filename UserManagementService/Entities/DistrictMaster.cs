namespace UserManagementService.Entities
{
    public class DistrictMaster
    {
        public long DistrictId { get; set; }
        public long StateId { get; set; }
        public int DistrictCode { get; set; }
        public int DivisionCode { get; set; }   // FK → division_master.division_code
        public string DistrictName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
