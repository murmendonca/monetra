using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Invitations;

/// <summary>Aceita o convite com o usuário logado (o e-mail precisa ser o mesmo do convite).</summary>
public class AcceptInvitationCommand : BaseCommand<WorkspaceResponse>
{
    [JsonIgnore]
    public string Token { get; set; } = string.Empty;
}
