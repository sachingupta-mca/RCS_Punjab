namespace UserManagementService.Entities
{
    public class DivisionMaster
    {
        public long Id { get; set; }
        public int StateCode { get; set; }
        public int DivisionCode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? HindiName { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
