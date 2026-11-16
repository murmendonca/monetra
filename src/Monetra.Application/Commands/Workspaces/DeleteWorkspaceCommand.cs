using Monetra.Application.Common;

namespace Monetra.Application.Commands.Workspaces;

/// <summary>Exclui o espaço e todos os dados dele (meses, lançamentos, cartões, fixos, convites e membros). Somente o dono.</summary>
public class DeleteWorkspaceCommand : BaseCommand<bool>
{
    public int WorkspaceId { get; init; }
}
