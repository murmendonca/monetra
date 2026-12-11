using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Groups;
using Monetra.Application.Queries.Groups;

namespace Monetra.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:int}/groups")]
public class GroupController(IMediator mediator) : BaseController
{
    /// <summary>Lista os grupos de lançamento do espaço, na ordem da tela do mês.</summary>
    [HttpGet]
    public async Task<IActionResult> ListAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListGroupsQuery { WorkspaceId = workspaceId }, ct));

    /// <summary>Cria um grupo no fim da lista.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromRoute] int workspaceId, [FromBody] CreateGroupCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        var result = await mediator.Send(command, ct);
        return HandleCreated(result, $"api/v1/workspaces/{workspaceId}/groups/{result.Value?.Id}");
    }

    /// <summary>Renomeia, ativa ou desativa o grupo (desativado some das opções de novos lançamentos).</summary>
    [HttpPut("{groupId:int}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] int workspaceId, [FromRoute] int groupId, [FromBody] UpdateGroupCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        command.GroupId = groupId;
        return HandleResult(await mediator.Send(command, ct));
    }

    /// <summary>Exclui o grupo; o que estiver nele vai para o grupo informado em moveToGroupId.</summary>
    [HttpDelete("{groupId:int}")]
    public async Task<IActionResult> DeleteAsync([FromRoute] int workspaceId, [FromRoute] int groupId, [FromQuery] int? moveToGroupId, CancellationToken ct)
        => HandleNoContent(await mediator.Send(new DeleteGroupCommand { WorkspaceId = workspaceId, GroupId = groupId, MoveToGroupId = moveToGroupId }, ct));

    /// <summary>Define a ordem de todos os grupos do espaço.</summary>
    [HttpPut("order")]
    public async Task<IActionResult> ReorderAsync([FromRoute] int workspaceId, [FromBody] ReorderGroupsCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        return HandleNoContent(await mediator.Send(command, ct));
    }
}
