using Monetra.Application.Responses;
using Monetra.Domain.Entities;

namespace Monetra.Application.Services;

/// <summary>Envia o e-mail do convite e devolve o link (o envio pode falhar sem perder o convite).</summary>
public interface IInvitationSender
{
    Task<InvitationLinkResponse> SendAsync(Invitation invitation, string token, string workspaceName, CancellationToken ct = default);
}
