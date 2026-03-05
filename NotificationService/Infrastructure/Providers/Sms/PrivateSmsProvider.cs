using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Infrastructure.HTTP;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Infrastructure.Providers.Sms;

public class PrivateSmsProvider : HttpNotificationProviderBase, ISmsProvider
{
    public PrivateSmsProvider(IResilientHttpClient resilientHttpClient, IProviderRepository providerRepository)
        : base(resilientHttpClient, providerRepository)
    {
    }

    public override string Name => "PrivateSmsProvider";
    protected override NotificationChannel Channel => NotificationChannel.Sms;

    protected override object BuildPayload(Notification notification, IEnumerable<NotificationRecipient> recipients)
    {
        return new
        {
            type = "transactional",
            body = notification.Body,
            placeholders = notification.Tokens.ToDictionary(),
            recipients = recipients.Select(r => new { phoneNumber = r.Address, r.Name })
        };
    }
}
