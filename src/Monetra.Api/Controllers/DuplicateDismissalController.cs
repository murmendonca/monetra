using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Duplicates;
using Monetra.Application.Queries.Duplicates;

namespace Monetra.Api.Controllers;

/// <summary>Pares de lançamentos marcados como "não é repetido" (o site deixa de mostrar a etiqueta "repetido?").</summary>
[Route("api/v1/workspaces/{workspaceId:int}/duplicate-dismissals")]
public class DuplicateDismissalController(IMediator mediator) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> ListAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListDuplicateDismissalsQuery { WorkspaceId = workspaceId }, ct));

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromRoute] int workspaceId, [FromBody] DismissDuplicateCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        return HandleResult(await mediator.Send(command, ct));
    }

    [HttpDelete("{dismissalId:int}")]
    public async Task<IActionResult> DeleteAsync([FromRoute] int workspaceId, [FromRoute] int dismissalId, CancellationToken ct)
        => HandleNoContent(await mediator.Send(new UndoDismissDuplicateCommand { WorkspaceId = workspaceId, DismissalId = dismissalId }, ct));
}
