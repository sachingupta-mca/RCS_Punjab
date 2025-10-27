using FluentValidation;
using NotificationService.DTOs;

namespace NotificationService.Validators;

public class ScheduleNotificationRequestValidator : AbstractValidator<ScheduleNotificationRequest>
{
    public ScheduleNotificationRequestValidator()
    {
        Include(new SendNotificationRequestValidator());

        RuleFor(x => x.SendAtUtc)
            .Must(BeInFuture)
            .WithMessage("sendAt must be at least 30 seconds in the future");
    }

    private bool BeInFuture(DateTime sendAtUtc) => sendAtUtc > DateTime.UtcNow.AddSeconds(30);
}
