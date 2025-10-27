namespace UserManagementService.Entities
{
    public class OtpEntry
    {
        public Guid Id { get; set; }
        public string Target { get; set; } // Email or Mobile
        public string Channel { get; set; } // 'email' or 'mobile'
        public string Otp { get; set; }
        public string IPAddress { get; set; }
        public bool IsVerified { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
