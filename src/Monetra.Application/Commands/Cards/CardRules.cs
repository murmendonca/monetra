using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Cards;

internal static class CardRules
{
    public static void Apply<T>(AbstractValidator<T> v, Func<T, int> groupId, Func<T, string> name, Func<T, string?> holder, Func<T, int> dueDay, Func<T, int?> closingDay)
    {
        v.RuleFor(x => groupId(x)).GreaterThan(0).WithMessage("Selecione o grupo das faturas.");
        v.RuleFor(x => name(x)).NotEmpty().WithMessage("O nome do cartão é obrigatório.")
            .MaximumLength(Card.NameMaxLength).WithMessage($"O nome do cartão deve ter no máximo {Card.NameMaxLength} caracteres.");
        v.RuleFor(x => holder(x)).MaximumLength(Card.HolderMaxLength)
            .WithMessage($"O titular deve ter no máximo {Card.HolderMaxLength} caracteres.");
        v.RuleFor(x => dueDay(x)).InclusiveBetween(1, 31).WithMessage("O dia de vencimento deve estar entre 1 e 31.");
        v.RuleFor(x => closingDay(x)).InclusiveBetween(1, 31).When(x => closingDay(x) is not null)
            .WithMessage("O dia de fechamento deve estar entre 1 e 31.");
    }
}
