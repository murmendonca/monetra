using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Members;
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

    /// <summary>Exclui o espaço e todos os dados dele (somente dono).</summary>
    [HttpDelete("{workspaceId:int}")]
    public async Task<IActionResult> DeleteAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleNoContent(await mediator.Send(new DeleteWorkspaceCommand { WorkspaceId = workspaceId }, ct));

    /// <summary>Lista os membros do espaço.</summary>
    /// <summary>Apaga todos os meses do espaço (e, se pedido, os fixos e parcelamentos). Só o dono.</summary>
    [HttpPost("{workspaceId:int}/clear-months")]
    public async Task<IActionResult> ClearMonthsAsync([FromRoute] int workspaceId, [FromBody] ClearWorkspaceMonthsCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        return HandleResult(await mediator.Send(command, ct));
    }

    [HttpGet("{workspaceId:int}/members")]
    public async Task<IActionResult> ListMembersAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListWorkspaceMembersQuery { WorkspaceId = workspaceId }, ct));

    /// <summary>Muda o papel de um membro entre editor e leitor (somente dono).</summary>
    [HttpPut("{workspaceId:int}/members/{userId:guid}")]
    public async Task<IActionResult> ChangeMemberRoleAsync([FromRoute] int workspaceId, [FromRoute] Guid userId, [FromBody] ChangeMemberRoleCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.UserId = userId;
        return HandleNoContent(await mediator.Send(command, ct));
    }

    /// <summary>Remove um membro (dono) ou sai do espaço (o próprio usuário).</summary>
    [HttpDelete("{workspaceId:int}/members/{userId:guid}")]
    public async Task<IActionResult> RemoveMemberAsync([FromRoute] int workspaceId, [FromRoute] Guid userId, CancellationToken ct)
        => HandleNoContent(await mediator.Send(new RemoveMemberCommand { WorkspaceId = workspaceId, UserId = userId }, ct));
}
