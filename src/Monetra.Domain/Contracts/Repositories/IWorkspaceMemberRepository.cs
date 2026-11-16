using Monetra.Domain.Entities;
using Monetra.Domain.Models.Workspaces;

namespace Monetra.Domain.Contracts.Repositories;

public interface IWorkspaceMemberRepository : IBaseRepository<WorkspaceMember, int>
{
    Task<WorkspaceMember?> FindAsync(int workspaceId, Guid userId, CancellationToken ct = default);

    Task<bool> IsEmailMemberAsync(int workspaceId, string email, CancellationToken ct = default);

    Task<bool> UserHasAnyWorkspaceAsync(Guid userId, CancellationToken ct = default);

    Task<IReadOnlyList<WorkspaceMemberSummary>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default);
}
