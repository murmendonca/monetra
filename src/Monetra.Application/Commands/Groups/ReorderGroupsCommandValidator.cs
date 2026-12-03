using FluentValidation;

namespace Monetra.Application.Commands.Groups;

public class ReorderGroupsCommandValidator : AbstractValidator<ReorderGroupsCommand>
{
    public ReorderGroupsCommandValidator()
    {
        RuleFor(c => c.GroupIds).NotEmpty().WithMessage("Informe a nova ordem dos grupos.")
            .Must(ids => ids.Distinct().Count() == ids.Count).WithMessage("A ordem tem grupos repetidos.");
    }
}
