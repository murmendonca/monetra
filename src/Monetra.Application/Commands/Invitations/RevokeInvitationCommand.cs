using Monetra.Application.Common;

namespace Monetra.Application.Commands.Invitations;

public class RevokeInvitationCommand : BaseCommand<bool>
{
    public int WorkspaceId { get; init; }
    public int InvitationId { get; init; }
}
