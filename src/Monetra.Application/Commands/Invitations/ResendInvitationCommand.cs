using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Invitations;

/// <summary>Gera um novo link (o anterior deixa de valer) e reenvia o e-mail.</summary>
public class ResendInvitationCommand : BaseCommand<InvitationLinkResponse>
{
    public int WorkspaceId { get; init; }
    public int InvitationId { get; init; }
}
