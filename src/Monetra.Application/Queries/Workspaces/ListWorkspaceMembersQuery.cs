using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Workspaces;

public class ListWorkspaceMembersQuery : BaseQuery<IReadOnlyList<WorkspaceMemberResponse>>
{
    public int WorkspaceId { get; init; }
}
