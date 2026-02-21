namespace UserManagementService.Entities
{
    public class OtpEntry
    {
        public Guid Id { get; set; }
        public string Target { get; set; } = string.Empty;   // Email or Mobile
        public string Channel { get; set; } = string.Empty;  // 'email' or 'mobile'
        public string OtpCode { get; set; } = string.Empty;  // maps to otp_code column
        public string? IPAddress { get; set; }
        public bool IsUsed { get; set; }     // maps to is_used column
        public DateTime ExpiresAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
