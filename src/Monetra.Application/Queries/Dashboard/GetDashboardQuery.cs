using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Dashboard;

/// <summary>Período em meses (inclusive). Sem período, vale os últimos 12 meses até o mês atual.</summary>
public class GetDashboardQuery : BaseQuery<DashboardResponse>
{
    public const int MaxMonths = 120;

    public int WorkspaceId { get; init; }
    public int? FromYear { get; init; }
    public int? FromMonth { get; init; }
    public int? ToYear { get; init; }
    public int? ToMonth { get; init; }
}
