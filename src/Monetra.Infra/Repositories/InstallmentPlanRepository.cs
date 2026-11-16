using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Domain.Models.Installments;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class InstallmentPlanRepository(AppDbContext context)
    : BaseRepository<InstallmentPlan, int>(context), IInstallmentPlanRepository
{
    public Task<InstallmentPlan?> FindAsync(int workspaceId, int planId, CancellationToken ct = default) =>
        DbSet.Include(p => p.Group).FirstOrDefaultAsync(p => p.WorkspaceId == workspaceId && p.Id == planId, ct);

    public async Task<IReadOnlyList<InstallmentPlanProgress>> ListWithProgressAsync(int workspaceId, CancellationToken ct = default)
    {
        var rows = await DbSet.AsNoTracking().Include(p => p.Group)
            .Where(p => p.WorkspaceId == workspaceId)
            .OrderBy(p => p.FirstMonth).ThenBy(p => p.Description)
            .Select(p => new
            {
                Plan = p,
                PaidInstallments = Context.Entries.Count(e => e.InstallmentPlanId == p.Id && e.PaidOn != null),
                PaidAmount = Context.Entries.Where(e => e.InstallmentPlanId == p.Id && e.PaidOn != null).Sum(e => (decimal?)e.Amount) ?? 0m
            })
            .ToListAsync(ct);

        return rows.Select(r => new InstallmentPlanProgress(r.Plan, r.PaidInstallments, r.PaidAmount)).ToList();
    }

    public async Task<IReadOnlyList<InstallmentPlan>> ListStartedByAsync(int workspaceId, DateOnly reference, CancellationToken ct = default) =>
        await DbSet.Include(p => p.Group)
            .Where(p => p.WorkspaceId == workspaceId && p.FirstMonth <= reference)
            .ToListAsync(ct);
}
