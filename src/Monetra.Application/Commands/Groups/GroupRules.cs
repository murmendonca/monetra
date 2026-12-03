using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Groups;

internal static class GroupRules
{
    public static void ApplyName<T>(AbstractValidator<T> v, Func<T, string> name) =>
        v.RuleFor(x => name(x)).NotEmpty().WithMessage("O nome do grupo é obrigatório.")
            .MaximumLength(Group.NameMaxLength).WithMessage($"O nome do grupo deve ter no máximo {Group.NameMaxLength} caracteres.");
}
