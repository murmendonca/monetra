using FluentValidation;

namespace Monetra.Application.Commands.Cards;

public class CreateCardCommandValidator : AbstractValidator<CreateCardCommand>
{
    public CreateCardCommandValidator() => CardRules.Apply(this, c => c.GroupId, c => c.Name, c => c.Holder, c => c.DueDay, c => c.ClosingDay);
}
