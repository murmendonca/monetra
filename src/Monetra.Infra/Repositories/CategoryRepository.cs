using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class CategoryRepository(AppDbContext context) : BaseRepository<Category, int>(context), ICategoryRepository
{
    public Task<Category?> FindAsync(int workspaceId, int categoryId, CancellationToken ct = default) =>
        DbSet.FirstOrDefaultAsync(c => c.WorkspaceId == workspaceId && c.Id == categoryId, ct);

    public async Task<IReadOnlyList<Category>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.AsNoTracking()
            .Where(c => c.WorkspaceId == workspaceId)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);
}
