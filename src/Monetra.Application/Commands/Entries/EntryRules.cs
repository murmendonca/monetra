using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Entries;

/// <summary>Regras de validação compartilhadas entre criar e editar lançamento.</summary>
internal static class EntryRules
{
    public static void Apply<T>(AbstractValidator<T> v,
        Func<T, int> groupId, Func<T, string> description, Func<T, decimal> amount,
        Func<T, int?> dueDay, Func<T, string?> notes)
    {
        v.RuleFor(x => groupId(x)).GreaterThan(0).WithMessage("Selecione o grupo.");
        v.RuleFor(x => description(x))
            .NotEmpty().WithMessage("A descrição é obrigatória.")
            .MaximumLength(Entry.DescriptionMaxLength)
            .WithMessage($"A descrição deve ter no máximo {Entry.DescriptionMaxLength} caracteres.");
        v.RuleFor(x => amount(x))
            .InclusiveBetween(0, Entry.MaxAmount).WithMessage("Valor inválido.")
            .PrecisionScale(14, 2, ignoreTrailingZeros: true).WithMessage("O valor deve ter no máximo 2 casas decimais.");
        v.RuleFor(x => dueDay(x)).InclusiveBetween(1, 31).When(x => dueDay(x).HasValue)
            .WithMessage("O dia de vencimento deve estar entre 1 e 31.");
        v.RuleFor(x => notes(x)).MaximumLength(Entry.NotesMaxLength)
            .WithMessage($"A observação deve ter no máximo {Entry.NotesMaxLength} caracteres.");
    }
}
