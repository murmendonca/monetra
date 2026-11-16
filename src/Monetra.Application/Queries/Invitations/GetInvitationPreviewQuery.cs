using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Invitations;

/// <summary>Dados públicos do convite (acessível sem login, para a tela de aceite).</summary>
public class GetInvitationPreviewQuery : BaseQuery<InvitationPreviewResponse>
{
    public string Token { get; init; } = string.Empty;
}
