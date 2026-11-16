using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Recurrences;
using Monetra.Application.Queries.Recurrences;

namespace Monetra.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:int}/recurrences")]
public class RecurrenceController(IMediator mediator) : BaseController
{
    /// <summary>Lista as recorrências (lançamentos fixos mensais) do espaço.</summary>
    [HttpGet]
    public async Task<IActionResult> ListAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListRecurrencesQuery { WorkspaceId = workspaceId }, ct));

    /// <summary>Cria uma recorrência e lança nos meses já abertos a partir do mês inicial.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromRoute] int workspaceId, [FromBody] CreateRecurrenceCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        var result = await mediator.Send(command, ct);
        return HandleCreated(result, $"api/v1/workspaces/{workspaceId}/recurrences/{result.Value?.Id}");
    }

    /// <summary>Altera a recorrência; opcionalmente atualiza os lançamentos pendentes dos meses abertos.</summary>
    [HttpPut("{recurrenceId:int}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] int workspaceId, [FromRoute] int recurrenceId, [FromBody] UpdateRecurrenceCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.RecurrenceId = recurrenceId;
        return HandleResult(await mediator.Send(command, ct));
    }

    /// <summary>Encerra a recorrência após o mês informado.</summary>
    [HttpPost("{recurrenceId:int}/end")]
    public async Task<IActionResult> EndAsync([FromRoute] int workspaceId, [FromRoute] int recurrenceId, [FromBody] EndRecurrenceCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.RecurrenceId = recurrenceId;
        return HandleNoContent(await mediator.Send(command, ct));
    }
}
