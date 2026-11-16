using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Workspaces;

public class CreateWorkspaceCommand : BaseCommand<WorkspaceResponse>
{
    public string Name { get; set; } = string.Empty;
}
