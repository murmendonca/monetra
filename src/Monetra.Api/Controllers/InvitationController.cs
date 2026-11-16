using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Invitations;
using Monetra.Application.Queries.Invitations;

namespace Monetra.Api.Controllers;

[Route("api/v1")]
public class InvitationController(IMediator mediator) : BaseController
{
    /// <summary>Convites pendentes do espaço (somente dono).</summary>
    [HttpGet("workspaces/{workspaceId:int}/invitations")]
    public async Task<IActionResult> ListAsync([FromRoute] int workspaceId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ListInvitationsQuery { WorkspaceId = workspaceId }, ct));

    /// <summary>Convida por e-mail (somente dono). Devolve o link para copiar.</summary>
    [HttpPost("workspaces/{workspaceId:int}/invitations")]
    public async Task<IActionResult> CreateAsync([FromRoute] int workspaceId, [FromBody] CreateInvitationCommand command, CancellationToken ct)
    {
        command.WorkspaceId = workspaceId;
        return HandleResult(await mediator.Send(command, ct));
    }

    /// <summary>Gera um novo link e reenvia o e-mail.</summary>
    [HttpPost("workspaces/{workspaceId:int}/invitations/{invitationId:int}/resend")]
    public async Task<IActionResult> ResendAsync([FromRoute] int workspaceId, [FromRoute] int invitationId, CancellationToken ct)
        => HandleResult(await mediator.Send(new ResendInvitationCommand { WorkspaceId = workspaceId, InvitationId = invitationId }, ct));

    /// <summary>Cancela o convite.</summary>
    [HttpDelete("workspaces/{workspaceId:int}/invitations/{invitationId:int}")]
    public async Task<IActionResult> RevokeAsync([FromRoute] int workspaceId, [FromRoute] int invitationId, CancellationToken ct)
        => HandleNoContent(await mediator.Send(new RevokeInvitationCommand { WorkspaceId = workspaceId, InvitationId = invitationId }, ct));

    /// <summary>Dados públicos do convite (sem login), para a tela de aceite.</summary>
    [AllowAnonymous]
    [HttpGet("invitations/{token}")]
    public async Task<IActionResult> PreviewAsync([FromRoute] string token, CancellationToken ct)
        => HandleResult(await mediator.Send(new GetInvitationPreviewQuery { Token = token }, ct));

    /// <summary>Aceita o convite com o usuário logado.</summary>
    [HttpPost("invitations/{token}/accept")]
    public async Task<IActionResult> AcceptAsync([FromRoute] string token, CancellationToken ct)
        => HandleResult(await mediator.Send(new AcceptInvitationCommand { Token = token }, ct));
}
