using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Groups;

public class ListGroupsQuery : BaseQuery<IReadOnlyList<GroupResponse>>
{
    public int WorkspaceId { get; init; }
}
