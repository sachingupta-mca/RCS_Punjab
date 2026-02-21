namespace UserManagementService.DTOs.Location
{
    public class DivisionUpsertRequest
    {
        public int StateCode { get; set; }
        public int DivisionCode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? HindiName { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CircleUpsertRequest
    {
        public int StateCode { get; set; }
        public int DistrictCode { get; set; }
        public int BlockCode { get; set; }
        public int CircleCode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? HindiName { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
