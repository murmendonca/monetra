using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class DuplicateDismissalRepository(AppDbContext context) : BaseRepository<DuplicateDismissal, int>(context), IDuplicateDismissalRepository
{
    public Task<DuplicateDismissal?> FindAsync(int workspaceId, int dismissalId, CancellationToken ct = default) =>
        DbSet.FirstOrDefaultAsync(d => d.WorkspaceId == workspaceId && d.Id == dismissalId, ct);

    public Task<DuplicateDismissal?> FindByKeyAsync(int workspaceId, string key, CancellationToken ct = default) =>
        DbSet.FirstOrDefaultAsync(d => d.WorkspaceId == workspaceId && d.Key == key, ct);

    public async Task<IReadOnlyList<DuplicateDismissal>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.AsNoTracking().Where(d => d.WorkspaceId == workspaceId).OrderBy(d => d.Id).ToListAsync(ct);
}
