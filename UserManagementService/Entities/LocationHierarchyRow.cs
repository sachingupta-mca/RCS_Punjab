namespace UserManagementService.Entities
{
    public class LocationHierarchyRow
    {
        public long StateId { get; set; }
        public string StateCode { get; set; } = string.Empty;
        public string StateName { get; set; } = string.Empty;

        public long? DistrictId { get; set; }
        public int? DistrictCode { get; set; }
        public string? DistrictName { get; set; }

        public long? BlockId { get; set; }
        public int? BlockCode { get; set; }
        public string? BlockName { get; set; }
    }
}
