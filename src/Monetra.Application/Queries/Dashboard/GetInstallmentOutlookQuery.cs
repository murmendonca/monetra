using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Dashboard;

public class GetInstallmentOutlookQuery : BaseQuery<InstallmentOutlookResponse>
{
    public int WorkspaceId { get; init; }
}
