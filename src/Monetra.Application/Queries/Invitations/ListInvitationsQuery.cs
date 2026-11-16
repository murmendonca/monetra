using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Invitations;

public class ListInvitationsQuery : BaseQuery<IReadOnlyList<InvitationResponse>>
{
    public int WorkspaceId { get; init; }
}
