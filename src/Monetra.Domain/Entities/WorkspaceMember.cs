using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

public class WorkspaceMember : Entity<int>
{
    public int WorkspaceId { get; private set; }
    public Guid UserId { get; private set; }
    public WorkspaceRole Role { get; private set; }

    private WorkspaceMember()
    { }

    internal WorkspaceMember(Workspace workspace, Guid userId, WorkspaceRole role)
    {
        Workspace = workspace;
        UserId = userId;
        Role = role;
    }

    public WorkspaceMember(int workspaceId, Guid userId, WorkspaceRole role)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Usuário inválido.");

        WorkspaceId = workspaceId;
        UserId = userId;
        Role = role;
    }

    public Workspace? Workspace { get; private set; }

    public bool CanAtLeast(WorkspaceRole required) => Role >= required;

    public bool IsOwner => Role == WorkspaceRole.Owner;

    public void ChangeRole(WorkspaceRole role)
    {
        if (Role == WorkspaceRole.Owner)
            throw new DomainException("O papel do dono do espaço não pode ser alterado.");

        if (role == WorkspaceRole.Owner)
            throw new DomainException("Não é possível transformar um membro em dono.");

        Role = role;
    }
}
