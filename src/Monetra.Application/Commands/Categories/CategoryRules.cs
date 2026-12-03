using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Categories;

internal static class CategoryRules
{
    public static void ApplyName<T>(AbstractValidator<T> v, Func<T, string> name) =>
        v.RuleFor(x => name(x)).NotEmpty().WithMessage("O nome da categoria é obrigatório.")
            .MaximumLength(Category.NameMaxLength).WithMessage($"O nome da categoria deve ter no máximo {Category.NameMaxLength} caracteres.");
}
