namespace NotificationService.Configuration;

public class NotificationSchedulerOptions
{
    public int PollingIntervalSeconds { get; set; } = 5;
    public int BatchSize { get; set; } = 10;
}
