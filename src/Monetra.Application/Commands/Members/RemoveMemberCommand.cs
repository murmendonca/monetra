using Monetra.Application.Common;

namespace Monetra.Application.Commands.Members;

/// <summary>O dono remove alguém do espaço, ou o próprio membro sai. O dono não pode sair do próprio espaço.</summary>
public class RemoveMemberCommand : BaseCommand<bool>
{
    public int WorkspaceId { get; init; }
    public Guid UserId { get; init; }
}
