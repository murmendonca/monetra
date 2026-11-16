using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Cards;
using Monetra.Application.Queries.Cards;

namespace Monetra.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:int}/cards")]
public class CardController(IMediator mediator) : BaseController
{
    /// <summary>Lista os cartões do espaço.</summary>
    [HttpGet]
    public async Task<IActionResult> ListAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListCardsQuery { WorkspaceId = workspaceId }, ct));

    /// <summary>Cadastra um cartão; a fatura dele é criada nos meses abertos a partir do atual.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromRoute] int workspaceId, [FromBody] CreateCardCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        var result = await mediator.Send(command, ct);
        return HandleCreated(result, $"api/v1/workspaces/{workspaceId}/cards/{result.Value?.Id}");
    }

    /// <summary>Altera o cartão (faturas não pagas a partir do mês atual acompanham nome e vencimento).</summary>
    [HttpPut("{cardId:int}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] int workspaceId, [FromRoute] int cardId, [FromBody] UpdateCardCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.CardId = cardId;
        return HandleResult(await mediator.Send(command, ct));
    }

    /// <summary>Ativa ou desativa o cartão.</summary>
    [HttpPut("{cardId:int}/active")]
    public async Task<IActionResult> SetActiveAsync([FromRoute] int workspaceId, [FromRoute] int cardId, [FromBody] SetCardActiveCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.CardId = cardId;
        return HandleNoContent(await mediator.Send(command, ct));
    }
}
