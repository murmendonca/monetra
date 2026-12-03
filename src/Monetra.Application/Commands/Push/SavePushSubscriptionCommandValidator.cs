using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Push;

public class SavePushSubscriptionCommandValidator : AbstractValidator<SavePushSubscriptionCommand>
{
    public SavePushSubscriptionCommandValidator()
    {
        RuleFor(c => c.Endpoint).NotEmpty().MaximumLength(PushSubscription.EndpointMaxLength)
            .Must(e => Uri.TryCreate(e, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
            .WithMessage("Endereço de notificação inválido.");
        RuleFor(c => c.P256dh).NotEmpty().MaximumLength(PushSubscription.KeyMaxLength);
        RuleFor(c => c.Auth).NotEmpty().MaximumLength(PushSubscription.KeyMaxLength);
    }
}
