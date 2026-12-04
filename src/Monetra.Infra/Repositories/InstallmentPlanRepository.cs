using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Domain.Models.Installments;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class InstallmentPlanRepository(AppDbContext context)
    : BaseRepository<InstallmentPlan, int>(context), IInstallmentPlanRepository
{
    public async Task<IReadOnlyList<InstallmentPlan>> ListAllForRemovalAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.Where(p => p.WorkspaceId == workspaceId).ToListAsync(ct);

    public Task<InstallmentPlan?> FindAsync(int workspaceId, int planId, CancellationToken ct = default) =>
        DbSet.Include(p => p.Group).Include(p => p.Card).FirstOrDefaultAsync(p => p.WorkspaceId == workspaceId && p.Id == planId, ct);

    public async Task<IReadOnlyList<InstallmentPlanProgress>> ListWithProgressAsync(int workspaceId, CancellationToken ct = default)
    {
        var rows = await DbSet.AsNoTracking().Include(p => p.Group).Include(p => p.Card)
            .Where(p => p.WorkspaceId == workspaceId)
            .OrderBy(p => p.FirstMonth).ThenBy(p => p.Description)
            .Select(p => new
            {
                Plan = p,
                // Parcela paga = lançamento pago, ou compra cuja fatura foi paga (parcelado no cartão).
                PaidInstallments = Context.Entries.Count(e => e.InstallmentPlanId == p.Id && e.PaidOn != null)
                                   + Context.CardPurchases.Count(c => c.InstallmentPlanId == p.Id && c.Entry!.PaidOn != null),
                PaidAmount = (Context.Entries.Where(e => e.InstallmentPlanId == p.Id && e.PaidOn != null).Sum(e => (decimal?)e.Amount) ?? 0m)
                             + (Context.CardPurchases.Where(c => c.InstallmentPlanId == p.Id && c.Entry!.PaidOn != null).Sum(c => (decimal?)c.Amount) ?? 0m)
            })
            .ToListAsync(ct);

        return rows.Select(r => new InstallmentPlanProgress(r.Plan, r.PaidInstallments, r.PaidAmount)).ToList();
    }

    public async Task<IReadOnlyList<InstallmentPlan>> ListStartedByAsync(int workspaceId, DateOnly reference, CancellationToken ct = default) =>
        await DbSet.Include(p => p.Group).Include(p => p.Card).ThenInclude(c => c!.Group)
            .Where(p => p.WorkspaceId == workspaceId && p.FirstMonth <= reference)
            .ToListAsync(ct);
}
