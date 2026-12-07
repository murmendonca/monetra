using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface IDuplicateDismissalRepository : IBaseRepository<DuplicateDismissal, int>
{
    Task<DuplicateDismissal?> FindAsync(int workspaceId, int dismissalId, CancellationToken ct = default);

    Task<DuplicateDismissal?> FindByKeyAsync(int workspaceId, string key, CancellationToken ct = default);

    Task<IReadOnlyList<DuplicateDismissal>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default);
}
