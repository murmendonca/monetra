using FluentValidation;

namespace Monetra.Application.Commands.Groups;

public class UpdateGroupCommandValidator : AbstractValidator<UpdateGroupCommand>
{
    public UpdateGroupCommandValidator()
    {
        GroupRules.ApplyName(this, c => c.Name);
        RuleFor(c => c.Kind).IsInEnum().When(c => c.Kind is not null).WithMessage("Tipo de grupo inválido.");
    }
}
