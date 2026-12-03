using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface IGroupRepository : IBaseRepository<Group, int>
{
    Task<Group?> FindAsync(int workspaceId, int groupId, CancellationToken ct = default);

    Task<IReadOnlyList<Group>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default);

    /// <summary>Mesma lista, rastreada pelo contexto para ser alterada (ex.: reordenar).</summary>
    Task<IReadOnlyList<Group>> ListTrackedByWorkspaceAsync(int workspaceId, CancellationToken ct = default);
}
