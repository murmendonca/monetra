using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class MonthRepository(AppDbContext context) : BaseRepository<Month, int>(context), IMonthRepository
{
    public Task<Month?> FindByReferenceAsync(int workspaceId, DateOnly reference, CancellationToken ct = default) =>
        DbSet.Include(m => m.Entries).ThenInclude(e => e.Group)
            .AsSplitQuery()
            .FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.Reference == reference, ct);

    public Task<Month?> FindAsync(int workspaceId, int monthId, CancellationToken ct = default) =>
        DbSet.FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.Id == monthId, ct);

    public Task<bool> ExistsAsync(int workspaceId, DateOnly reference, CancellationToken ct = default) =>
        DbSet.AnyAsync(m => m.WorkspaceId == workspaceId && m.Reference == reference, ct);
}
