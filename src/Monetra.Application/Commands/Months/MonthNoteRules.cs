using System.Linq.Expressions;
using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Months;

internal static class MonthNoteRules
{
    public static void Apply<T>(AbstractValidator<T> validator, Expression<Func<T, string?>> title, Expression<Func<T, string>> content)
    {
        validator.RuleFor(title)
            .MaximumLength(MonthNote.TitleMaxLength)
            .WithMessage($"O título deve ter no máximo {MonthNote.TitleMaxLength} caracteres.");

        validator.RuleFor(content)
            .NotEmpty().WithMessage("Escreva a anotação.")
            .MaximumLength(MonthNote.ContentMaxLength)
            .WithMessage($"A anotação deve ter no máximo {MonthNote.ContentMaxLength} caracteres.");
    }
}
