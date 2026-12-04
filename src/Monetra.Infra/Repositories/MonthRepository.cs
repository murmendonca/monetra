using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class MonthRepository(AppDbContext context) : BaseRepository<Month, int>(context), IMonthRepository
{
    public Task<Month?> FindByReferenceAsync(int workspaceId, DateOnly reference, CancellationToken ct = default) =>
        WithEntries().Include(m => m.Notes).FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.Reference == reference, ct);

    public async Task<IReadOnlyList<Month>> ListOpenFromAsync(int workspaceId, DateOnly fromReference, CancellationToken ct = default) =>
        await WithEntries()
            .Where(m => m.WorkspaceId == workspaceId && m.Reference >= fromReference && m.ClosedAt == null)
            .OrderBy(m => m.Reference)
            .ToListAsync(ct);

    private IQueryable<Month> WithEntries() =>
        DbSet.Include(m => m.Entries).ThenInclude(e => e.Group)
            .Include(m => m.Entries).ThenInclude(e => e.InstallmentPlan)
            .Include(m => m.Entries).ThenInclude(e => e.Card)
            .Include(m => m.Entries).ThenInclude(e => e.Purchases).ThenInclude(p => p.InstallmentPlan)
            .AsSplitQuery();

    public Task<Month?> FindAsync(int workspaceId, int monthId, CancellationToken ct = default) =>
        DbSet.FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.Id == monthId, ct);

    public Task<Month?> FindWithNotesAsync(int workspaceId, int monthId, CancellationToken ct = default) =>
        DbSet.Include(m => m.Notes).FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.Id == monthId, ct);

    public async Task<(DateOnly First, DateOnly Last)?> GetRangeAsync(int workspaceId, CancellationToken ct = default)
    {
        var range = await DbSet.Where(m => m.WorkspaceId == workspaceId)
            .GroupBy(_ => 1)
            .Select(g => new { First = g.Min(m => m.Reference), Last = g.Max(m => m.Reference) })
            .FirstOrDefaultAsync(ct);

        return range is null ? null : (range.First, range.Last);
    }

    public Task<bool> ExistsAsync(int workspaceId, DateOnly reference, CancellationToken ct = default) =>
        DbSet.AnyAsync(m => m.WorkspaceId == workspaceId && m.Reference == reference, ct);

    public async Task<IReadOnlyList<Month>> ListAllForRemovalAsync(int workspaceId, CancellationToken ct = default) =>
        await WithEntries().Include(m => m.Notes).AsSplitQuery().Where(m => m.WorkspaceId == workspaceId).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<DateOnly, bool>> ListReferencesAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId)
            .ToDictionaryAsync(m => m.Reference, m => m.ClosedAt != null, ct);
}
