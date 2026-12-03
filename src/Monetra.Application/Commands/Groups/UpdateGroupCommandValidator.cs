using FluentValidation;

namespace Monetra.Application.Commands.Groups;

public class UpdateGroupCommandValidator : AbstractValidator<UpdateGroupCommand>
{
    public UpdateGroupCommandValidator() => GroupRules.ApplyName(this, c => c.Name);
}
