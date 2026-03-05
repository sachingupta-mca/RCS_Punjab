namespace NotificationService.Domain.Entities;

public class NotificationRecipient
{
    public Guid Id { get; set; }
    public Guid NotificationId { get; set; }
    public string Address { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAtUtc { get; set; }
}
