using FluentValidation;
using NotificationService.DTOs;

namespace NotificationService.Validators;

public class SendNotificationRequestValidator : AbstractValidator<SendNotificationRequest>
{
    public SendNotificationRequestValidator()
    {
        RuleFor(x => x.Channel)
            .IsInEnum();

        RuleFor(x => x.Recipients)
            .NotEmpty()
            .WithMessage("At least one recipient is required");

        RuleForEach(x => x.Recipients)
            .ChildRules(recipient =>
            {
                recipient.RuleFor(r => r.Address)
                    .NotEmpty();
            });

        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.TemplateKey) || !string.IsNullOrWhiteSpace(x.Body))
            .WithMessage("Either templateKey or body must be supplied");
    }
}
