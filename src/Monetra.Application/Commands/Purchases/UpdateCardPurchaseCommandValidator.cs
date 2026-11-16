using FluentValidation;

namespace Monetra.Application.Commands.Purchases;

public class UpdateCardPurchaseCommandValidator : AbstractValidator<UpdateCardPurchaseCommand>
{
    public UpdateCardPurchaseCommandValidator() => PurchaseRules.Apply(this, c => c.Description, c => c.Amount);
}
