using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Queries.Groups;

namespace Monetra.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:int}/groups")]
public class GroupController(IMediator mediator) : BaseController
{
    /// <summary>Lista os grupos de lançamento do espaço.</summary>
    [HttpGet]
    public async Task<IActionResult> ListAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListGroupsQuery { WorkspaceId = workspaceId }, ct));
}
