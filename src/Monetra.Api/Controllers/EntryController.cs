using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Entries;
using Monetra.Application.Commands.Purchases;
using Monetra.Application.Queries.Entries;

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

    /// <summary>Cópias avulsas do lançamento nos meses abertos seguintes (para perguntar se o novo valor vale para elas).</summary>
    [HttpGet("{entryId:int}/following-copies")]
    public async Task<IActionResult> ListFollowingCopiesAsync([FromRoute] int workspaceId, [FromRoute] int entryId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListFollowingCopiesQuery { WorkspaceId = workspaceId, EntryId = entryId }, ct));

    /// <summary>Marca como pago ou volta para pendente.</summary>
    [HttpPut("{entryId:int}/paid")]
    public async Task<IActionResult> SetPaidAsync([FromRoute] int workspaceId, [FromRoute] int entryId, [FromBody] SetEntryPaidCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.EntryId = entryId;
        return HandleResult(await mediator.Send(command, ct));
    }

    /// <summary>Exclui um lançamento; com <c>includeFollowing</c>, também os pendentes dos meses seguintes (ver <see cref="DeleteEntryCommand"/>).</summary>
    [HttpDelete("{entryId:int}")]
    public async Task<IActionResult> DeleteAsync([FromRoute] int workspaceId, [FromRoute] int entryId, [FromQuery] bool includeFollowing, CancellationToken ct)
        => HandleNoContent(await mediator.Send(new DeleteEntryCommand { WorkspaceId = workspaceId, EntryId = entryId, IncludeFollowing = includeFollowing }, ct));

    /// <summary>Lança uma compra na fatura do cartão (com parcelas, as próximas vão para as faturas seguintes).</summary>
    [HttpPost("{entryId:int}/purchases")]
    public async Task<IActionResult> AddPurchaseAsync([FromRoute] int workspaceId, [FromRoute] int entryId, [FromBody] AddCardPurchaseCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.EntryId = entryId;
        return HandleResult(await mediator.Send(command, ct));
    }

    /// <summary>Altera uma compra da fatura.</summary>
    [HttpPut("{entryId:int}/purchases/{purchaseId:int}")]
    public async Task<IActionResult> UpdatePurchaseAsync([FromRoute] int workspaceId, [FromRoute] int entryId, [FromRoute] int purchaseId, [FromBody] UpdateCardPurchaseCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.EntryId = entryId;
        command.PurchaseId = purchaseId;
        return HandleResult(await mediator.Send(command, ct));
    }

    /// <summary>Remove uma compra da fatura.</summary>
    [HttpDelete("{entryId:int}/purchases/{purchaseId:int}")]
    public async Task<IActionResult> DeletePurchaseAsync([FromRoute] int workspaceId, [FromRoute] int entryId, [FromRoute] int purchaseId, CancellationToken ct)
        => HandleResult(await mediator.Send(new DeleteCardPurchaseCommand { WorkspaceId = workspaceId, EntryId = entryId, PurchaseId = purchaseId }, ct));
}
