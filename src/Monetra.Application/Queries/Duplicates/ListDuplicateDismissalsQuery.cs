using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Duplicates;

public class ListDuplicateDismissalsQuery : BaseQuery<IReadOnlyList<DuplicateDismissalResponse>>
{
    public int WorkspaceId { get; init; }
}
