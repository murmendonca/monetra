using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface ICategoryRepository : IBaseRepository<Category, int>
{
    Task<Category?> FindAsync(int workspaceId, int categoryId, CancellationToken ct = default);

    Task<IReadOnlyList<Category>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default);
}
