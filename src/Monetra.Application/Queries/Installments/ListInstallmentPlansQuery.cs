using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Installments;

public class ListInstallmentPlansQuery : BaseQuery<IReadOnlyList<InstallmentPlanResponse>>
{
    public int WorkspaceId { get; init; }
}
