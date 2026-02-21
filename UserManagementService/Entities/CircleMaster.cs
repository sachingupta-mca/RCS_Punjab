namespace UserManagementService.Entities
{
    public class CircleMaster
    {
        public long Id { get; set; }
        public int StateCode { get; set; }
        public int DistrictCode { get; set; }
        public int BlockCode { get; set; }
        public int CircleCode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? HindiName { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
