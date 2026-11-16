using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Workspaces;

public class CreateWorkspaceCommandValidator : AbstractValidator<CreateWorkspaceCommand>
{
    public CreateWorkspaceCommandValidator()
    {
        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("O nome do espaço é obrigatório.")
            .MaximumLength(Workspace.NameMaxLength)
            .WithMessage($"O nome do espaço deve ter no máximo {Workspace.NameMaxLength} caracteres.");
    }
}
