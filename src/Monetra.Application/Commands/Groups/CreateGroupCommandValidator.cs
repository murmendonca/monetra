using FluentValidation;

namespace Monetra.Application.Commands.Groups;

public class CreateGroupCommandValidator : AbstractValidator<CreateGroupCommand>
{
    public CreateGroupCommandValidator()
    {
        GroupRules.ApplyName(this, c => c.Name);
        RuleFor(c => c.Kind).IsInEnum().WithMessage("Escolha se o grupo é de entradas, despesas ou reserva.");
    }
}
