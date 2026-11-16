using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Purchases;

internal static class PurchaseRules
{
    public static void Apply<T>(AbstractValidator<T> v, Func<T, string> description, Func<T, decimal> amount)
    {
        v.RuleFor(x => description(x)).NotEmpty().WithMessage("A descrição é obrigatória.")
            .MaximumLength(Entry.DescriptionMaxLength)
            .WithMessage($"A descrição deve ter no máximo {Entry.DescriptionMaxLength} caracteres.");
        v.RuleFor(x => amount(x))
            .GreaterThan(0).WithMessage("O valor da compra deve ser maior que zero.")
            .LessThanOrEqualTo(Entry.MaxAmount).WithMessage("Valor inválido.")
            .PrecisionScale(14, 2, ignoreTrailingZeros: true).WithMessage("O valor deve ter no máximo 2 casas decimais.");
    }
}
