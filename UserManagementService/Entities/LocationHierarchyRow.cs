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

        public long? TehsilId { get; set; }
        public int? TehsilCode { get; set; }
        public string? TehsilName { get; set; }

        public long? CircleId { get; set; }
        public string? CircleCode { get; set; }
        public string? CircleName { get; set; }
    }
}
