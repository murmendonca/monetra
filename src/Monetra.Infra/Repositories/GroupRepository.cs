using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class GroupRepository(AppDbContext context) : BaseRepository<Group, int>(context), IGroupRepository
{
    public Task<Group?> FindAsync(int workspaceId, int groupId, CancellationToken ct = default) =>
        DbSet.FirstOrDefaultAsync(g => g.WorkspaceId == workspaceId && g.Id == groupId, ct);

    public async Task<IReadOnlyList<Group>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.AsNoTracking()
            .Where(g => g.WorkspaceId == workspaceId)
            .OrderBy(g => g.SortOrder).ThenBy(g => g.Name)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Group>> ListTrackedByWorkspaceAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.Where(g => g.WorkspaceId == workspaceId).OrderBy(g => g.SortOrder).ToListAsync(ct);
}
