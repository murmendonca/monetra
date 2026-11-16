using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Entries;

namespace Monetra.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:int}/entries")]
public class EntryController(IMediator mediator) : BaseController
{
    /// <summary>Edita um lançamento.</summary>
    [HttpPut("{entryId:int}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] int workspaceId, [FromRoute] int entryId, [FromBody] UpdateEntryCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.EntryId = entryId;
        return HandleResult(await mediator.Send(command, ct));
    }

    /// <summary>Marca como pago ou volta para pendente.</summary>
    [HttpPut("{entryId:int}/paid")]
    public async Task<IActionResult> SetPaidAsync([FromRoute] int workspaceId, [FromRoute] int entryId, [FromBody] SetEntryPaidCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.EntryId = entryId;
        return HandleResult(await mediator.Send(command, ct));
    }

    /// <summary>Exclui um lançamento.</summary>
    [HttpDelete("{entryId:int}")]
    public async Task<IActionResult> DeleteAsync([FromRoute] int workspaceId, [FromRoute] int entryId, CancellationToken ct)
        => HandleNoContent(await mediator.Send(new DeleteEntryCommand { WorkspaceId = workspaceId, EntryId = entryId }, ct));
}
