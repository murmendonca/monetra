using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Workspaces;
using Monetra.Application.Queries.Workspaces;

namespace Monetra.Api.Controllers;

[Route("api/v1/workspaces")]
public class WorkspaceController(IMediator mediator) : BaseController
{
    /// <summary>Lista os espaços dos quais o usuário participa.</summary>
    [HttpGet]
    public async Task<IActionResult> ListAsync(CancellationToken ct)
        => HandleResult(await mediator.Send(new ListMyWorkspacesQuery(), ct));

    /// <summary>Cria um espaço; o usuário vira o dono.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateWorkspaceCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return HandleCreated(result, $"api/v1/workspaces/{result.Value?.Id}");
    }

    /// <summary>Renomeia o espaço (somente dono).</summary>
    [HttpPut("{workspaceId:int}")]
    public async Task<IActionResult> RenameAsync([FromRoute] int workspaceId, [FromBody] RenameWorkspaceCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        return HandleNoContent(await mediator.Send(command, ct));
    }

    /// <summary>Lista os membros do espaço.</summary>
    [HttpGet("{workspaceId:int}/members")]
    public async Task<IActionResult> ListMembersAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListWorkspaceMembersQuery { WorkspaceId = workspaceId }, ct));
}
