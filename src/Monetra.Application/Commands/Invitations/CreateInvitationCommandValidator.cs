using FluentValidation;
using Monetra.Domain.Enums;

namespace Monetra.Application.Commands.Invitations;

public class CreateInvitationCommandValidator : AbstractValidator<CreateInvitationCommand>
{
    public CreateInvitationCommandValidator()
    {
        RuleFor(c => c.Email).NotEmpty().WithMessage("Informe o e-mail.")
            .EmailAddress().WithMessage("E-mail inválido.")
            .MaximumLength(320).WithMessage("E-mail inválido.");
        RuleFor(c => c.Role).Must(r => r is WorkspaceRole.Editor or WorkspaceRole.Viewer)
            .WithMessage("Escolha editor ou leitor.");
    }
}
