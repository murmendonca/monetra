using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Months;

public class GetMonthQuery : BaseQuery<MonthViewResponse>
{
    public int WorkspaceId { get; init; }
    public int Year { get; init; }
    public int Month { get; init; }
}
