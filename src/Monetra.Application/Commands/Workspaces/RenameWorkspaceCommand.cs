using System.Text.Json.Serialization;
using Monetra.Application.Common;

namespace Monetra.Application.Commands.Workspaces;

public class RenameWorkspaceCommand : BaseCommand<bool>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    public string Name { get; set; } = string.Empty;
}
