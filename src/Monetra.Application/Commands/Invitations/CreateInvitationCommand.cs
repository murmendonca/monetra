using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;
using Monetra.Domain.Enums;

namespace Monetra.Application.Commands.Invitations;

/// <summary>Convida alguém por e-mail para o espaço (somente o dono). Se já houver convite aberto para o e-mail, ele é renovado.</summary>
public class CreateInvitationCommand : BaseCommand<InvitationLinkResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    public string Email { get; set; } = string.Empty;
    public WorkspaceRole Role { get; set; } = WorkspaceRole.Editor;
}
