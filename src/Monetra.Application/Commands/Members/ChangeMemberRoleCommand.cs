using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Domain.Enums;

namespace Monetra.Application.Commands.Members;

/// <summary>Muda o papel de um membro entre editor e leitor (somente o dono).</summary>
public class ChangeMemberRoleCommand : BaseCommand<bool>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }

    public WorkspaceRole Role { get; set; }
}
