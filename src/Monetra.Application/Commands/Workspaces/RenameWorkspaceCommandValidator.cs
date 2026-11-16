using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Workspaces;

public class RenameWorkspaceCommandValidator : AbstractValidator<RenameWorkspaceCommand>
{
    public RenameWorkspaceCommandValidator()
    {
        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("O nome do espaço é obrigatório.")
            .MaximumLength(Workspace.NameMaxLength)
            .WithMessage($"O nome do espaço deve ter no máximo {Workspace.NameMaxLength} caracteres.");
    }
}
