using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Recurrences;

public class ListRecurrencesQuery : BaseQuery<IReadOnlyList<RecurrenceResponse>>
{
    public int WorkspaceId { get; init; }
}
