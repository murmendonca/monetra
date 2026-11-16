using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class EntryRepository(AppDbContext context) : BaseRepository<Entry, int>(context), IEntryRepository
{
    public Task<Entry?> FindAsync(int workspaceId, int entryId, CancellationToken ct = default) =>
        DbSet.Include(e => e.Month).Include(e => e.Group).Include(e => e.InstallmentPlan)
            .FirstOrDefaultAsync(e => e.WorkspaceId == workspaceId && e.Id == entryId, ct);

    public Task<int> CountPaidInstallmentsAsync(int planId, CancellationToken ct = default) =>
        DbSet.CountAsync(e => e.InstallmentPlanId == planId && e.PaidOn != null, ct);
}
