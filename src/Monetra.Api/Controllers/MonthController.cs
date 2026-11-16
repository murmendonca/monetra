using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Entries;
using Monetra.Application.Commands.Months;
using Monetra.Application.Queries.Months;

namespace Monetra.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:int}/months")]
public class MonthController(IMediator mediator) : BaseController
{
    /// <summary>Mês com lançamentos e resumo. Se ainda não foi aberto, "opened" vem false.</summary>
    [HttpGet("{year:int}/{month:int}")]
    public async Task<IActionResult> GetAsync([FromRoute] int workspaceId, [FromRoute] int year, [FromRoute] int month, CancellationToken ct)
        => HandleResult(await mediator.Send(new GetMonthQuery { WorkspaceId = workspaceId, Year = year, Month = month }, ct));

    /// <summary>Abre um mês, opcionalmente copiando os lançamentos do mês anterior.</summary>
    [HttpPost]
    public async Task<IActionResult> OpenAsync([FromRoute] int workspaceId, [FromBody] OpenMonthCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        var result = await mediator.Send(command, ct);
        return HandleCreated(result, $"api/v1/workspaces/{workspaceId}/months/{command.Year}/{command.Month}");
    }

    /// <summary>Atualiza as anotações do mês.</summary>
    [HttpPut("{monthId:int}/notes")]
    public async Task<IActionResult> UpdateNotesAsync([FromRoute] int workspaceId, [FromRoute] int monthId, [FromBody] UpdateMonthNotesCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.MonthId = monthId;
        return HandleNoContent(await mediator.Send(command, ct));
    }

    /// <summary>Fecha o mês (bloqueia alterações).</summary>
    [HttpPost("{monthId:int}/close")]
    public async Task<IActionResult> CloseAsync([FromRoute] int workspaceId, [FromRoute] int monthId, CancellationToken ct)
        => HandleNoContent(await mediator.Send(new SetMonthClosedCommand { WorkspaceId = workspaceId, MonthId = monthId, Closed = true }, ct));

    /// <summary>Reabre um mês fechado.</summary>
    [HttpPost("{monthId:int}/reopen")]
    public async Task<IActionResult> ReopenAsync([FromRoute] int workspaceId, [FromRoute] int monthId, CancellationToken ct)
        => HandleNoContent(await mediator.Send(new SetMonthClosedCommand { WorkspaceId = workspaceId, MonthId = monthId, Closed = false }, ct));

    /// <summary>Adiciona um lançamento (entrada ou despesa, conforme o grupo) ao mês.</summary>
    [HttpPost("{monthId:int}/entries")]
    public async Task<IActionResult> CreateEntryAsync([FromRoute] int workspaceId, [FromRoute] int monthId, [FromBody] CreateEntryCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.MonthId = monthId;
        var result = await mediator.Send(command, ct);
        return HandleCreated(result, $"api/v1/workspaces/{workspaceId}/entries/{result.Value?.Id}");
    }
}
