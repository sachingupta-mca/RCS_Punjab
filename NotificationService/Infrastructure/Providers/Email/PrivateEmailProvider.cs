using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Infrastructure.HTTP;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Infrastructure.Providers.Email;

public class PrivateEmailProvider : HttpNotificationProviderBase, IEmailProvider
{
    public PrivateEmailProvider(IResilientHttpClient resilientHttpClient, IProviderRepository providerRepository)
        : base(resilientHttpClient, providerRepository)
    {
    }

    public override string Name => "PrivateEmailProvider";
    protected override NotificationChannel Channel => NotificationChannel.Email;

    protected override object BuildPayload(Notification notification, IEnumerable<NotificationRecipient> recipients)
    {
        return new
        {
            subject = notification.Subject,
            body = notification.Body,
            tokens = notification.Tokens.ToDictionary(),
            recipients = recipients.Select(r => new { email = r.Address, r.Name })
        };
    }
}
