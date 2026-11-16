using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Installments;
using Monetra.Application.Queries.Installments;

namespace Monetra.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:int}/installment-plans")]
public class InstallmentPlanController(IMediator mediator) : BaseController
{
    /// <summary>Lista os parcelamentos com progresso (pagas, restantes e saldo a pagar).</summary>
    [HttpGet]
    public async Task<IActionResult> ListAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListInstallmentPlansQuery { WorkspaceId = workspaceId }, ct));

    /// <summary>Cria um parcelamento e lança as parcelas nos meses já abertos.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromRoute] int workspaceId, [FromBody] CreateInstallmentPlanCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        var result = await mediator.Send(command, ct);
        return HandleCreated(result, $"api/v1/workspaces/{workspaceId}/installment-plans/{result.Value?.Id}");
    }

    /// <summary>Altera o parcelamento; opcionalmente atualiza as parcelas pendentes dos meses abertos.</summary>
    [HttpPut("{planId:int}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] int workspaceId, [FromRoute] int planId, [FromBody] UpdateInstallmentPlanCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.PlanId = planId;
        return HandleResult(await mediator.Send(command, ct));
    }

    /// <summary>Encerra o parcelamento após o mês informado (quitação antecipada).</summary>
    [HttpPost("{planId:int}/end")]
    public async Task<IActionResult> EndAsync([FromRoute] int workspaceId, [FromRoute] int planId, [FromBody] EndInstallmentPlanCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.PlanId = planId;
        return HandleNoContent(await mediator.Send(command, ct));
    }
}
