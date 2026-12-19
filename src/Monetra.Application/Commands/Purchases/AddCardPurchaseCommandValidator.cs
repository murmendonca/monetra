using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Purchases;

public class AddCardPurchaseCommandValidator : AbstractValidator<AddCardPurchaseCommand>
{
    public AddCardPurchaseCommandValidator()
    {
        PurchaseRules.Apply(this, c => c.Description, c => c.Amount);
        RuleFor(c => c.Installments).InclusiveBetween(1, InstallmentPlan.MaxInstallments)
            .WithMessage($"O número de parcelas deve estar entre 1 e {InstallmentPlan.MaxInstallments}.");

        RuleFor(c => c.CurrentInstallment)
            .Must((c, current) => current >= 1 && current <= Math.Max(1, c.Installments))
            .WithMessage("A parcela desta fatura deve estar entre 1 e o total de parcelas.");
    }
}
