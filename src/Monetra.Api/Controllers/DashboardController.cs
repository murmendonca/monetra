using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Queries.Dashboard;

namespace Monetra.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:int}/dashboard")]
public class DashboardController(IMediator mediator) : BaseController
{
    /// <summary>Análise consolidada do período (padrão: últimos 12 meses até o mês atual).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAsync(
        [FromRoute] int workspaceId,
        [FromQuery] int? fromYear,
        [FromQuery] int? fromMonth,
        [FromQuery] int? toYear,
        [FromQuery] int? toMonth,
        CancellationToken ct)
        => HandleResult(await mediator.Send(new GetDashboardQuery
        {
            WorkspaceId = workspaceId,
            FromYear = fromYear,
            FromMonth = fromMonth,
            ToYear = toYear,
            ToMonth = toMonth,
        }, ct));

    /// <summary>Parcelas que faltam pagar a partir do mês atual: total, até quando e quanto cai em cada mês.</summary>
    [HttpGet("installments")]
    public async Task<IActionResult> GetInstallmentsAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new GetInstallmentOutlookQuery { WorkspaceId = workspaceId }, ct));
}
