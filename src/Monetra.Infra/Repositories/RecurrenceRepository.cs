using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class RecurrenceRepository(AppDbContext context) : BaseRepository<Recurrence, int>(context), IRecurrenceRepository
{
    public Task<Recurrence?> FindAsync(int workspaceId, int recurrenceId, CancellationToken ct = default) =>
        DbSet.Include(r => r.Group).FirstOrDefaultAsync(r => r.WorkspaceId == workspaceId && r.Id == recurrenceId, ct);

    public async Task<IReadOnlyList<Recurrence>> ListAllForRemovalAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.Where(r => r.WorkspaceId == workspaceId).ToListAsync(ct);

    public async Task<IReadOnlyList<Recurrence>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.AsNoTracking().Include(r => r.Group)
            .Where(r => r.WorkspaceId == workspaceId)
            .OrderBy(r => r.Group!.SortOrder).ThenBy(r => r.DueDay ?? 99).ThenBy(r => r.Description)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Recurrence>> ListApplicableAsync(int workspaceId, DateOnly reference, CancellationToken ct = default) =>
        await DbSet.Include(r => r.Group)
            .Where(r => r.WorkspaceId == workspaceId && r.StartMonth <= reference && (r.EndMonth == null || r.EndMonth >= reference))
            .ToListAsync(ct);
}
