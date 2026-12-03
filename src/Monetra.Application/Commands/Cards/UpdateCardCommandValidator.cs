using FluentValidation;

namespace Monetra.Application.Commands.Cards;

public class UpdateCardCommandValidator : AbstractValidator<UpdateCardCommand>
{
    public UpdateCardCommandValidator() => CardRules.Apply(this, c => c.GroupId, c => c.Name, c => c.Holder, c => c.DueDay, c => c.ClosingDay);
}
