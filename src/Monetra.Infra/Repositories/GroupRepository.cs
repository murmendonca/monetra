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

    public async Task<GroupUsage> CountUsageAsync(int groupId, CancellationToken ct = default) =>
        new(await Context.Entries.CountAsync(e => e.GroupId == groupId, ct),
            await Context.Recurrences.CountAsync(r => r.GroupId == groupId, ct),
            await Context.InstallmentPlans.CountAsync(p => p.GroupId == groupId, ct),
            await Context.Cards.CountAsync(c => c.GroupId == groupId, ct));

    public async Task MoveContentsAsync(int fromGroupId, Group target, CancellationToken ct = default)
    {
        foreach (var entry in await Context.Entries.Where(e => e.GroupId == fromGroupId).ToListAsync(ct))
            entry.MoveToGroup(target);
        foreach (var recurrence in await Context.Recurrences.Where(r => r.GroupId == fromGroupId).ToListAsync(ct))
            recurrence.MoveToGroup(target);
        foreach (var plan in await Context.InstallmentPlans.Where(p => p.GroupId == fromGroupId).ToListAsync(ct))
            plan.MoveToGroup(target);
        foreach (var card in await Context.Cards.Where(c => c.GroupId == fromGroupId).ToListAsync(ct))
            card.MoveToGroup(target);
    }
}
