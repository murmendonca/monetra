using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Models.Dashboard;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class EntryRepository(AppDbContext context) : BaseRepository<Entry, int>(context), IEntryRepository
{
    public Task<Entry?> FindAsync(int workspaceId, int entryId, CancellationToken ct = default) =>
        DbSet.Include(e => e.Month).Include(e => e.Group).Include(e => e.InstallmentPlan).Include(e => e.Card)
            .Include(e => e.Purchases).ThenInclude(p => p.InstallmentPlan)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.WorkspaceId == workspaceId && e.Id == entryId, ct);

    public async Task<int> CountPaidInstallmentsAsync(int planId, CancellationToken ct = default) =>
        await DbSet.CountAsync(e => e.InstallmentPlanId == planId && e.PaidOn != null, ct)
        + await Context.CardPurchases.CountAsync(p => p.InstallmentPlanId == planId && p.Entry!.PaidOn != null, ct);

    public async Task<int> HighestPaidInstallmentAsync(int planId, CancellationToken ct = default)
    {
        var entries = await DbSet.Where(e => e.InstallmentPlanId == planId && e.PaidOn != null).MaxAsync(e => e.InstallmentNumber, ct);
        var purchases = await Context.CardPurchases.Where(p => p.InstallmentPlanId == planId && p.Entry!.PaidOn != null).MaxAsync(p => p.InstallmentNumber, ct);
        return Math.Max(entries ?? 0, purchases ?? 0);
    }

    public async Task<decimal> SumSavedReserveAsync(int workspaceId, DateOnly beforeReference, CancellationToken ct = default) =>
        await DbSet.AsNoTracking()
            .Where(e => e.WorkspaceId == workspaceId
                        && e.Group!.Kind == EntryKind.Reserve
                        && e.PaidOn != null
                        && e.Month!.Reference < beforeReference)
            .SumAsync(e => e.Amount, ct);

    public async Task<IReadOnlyList<EntryFact>> ListFactsAsync(int workspaceId, DateOnly fromReference, DateOnly toReference, CancellationToken ct = default) =>
        await DbSet.AsNoTracking()
            .Where(e => e.WorkspaceId == workspaceId && e.Month!.Reference >= fromReference && e.Month.Reference <= toReference)
            .Select(e => new EntryFact(
                e.Month!.Reference, e.GroupId, e.Group!.Name, e.Group.SortOrder, e.Group.Kind, e.Description, e.Amount, e.PaidOn != null))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CategoryFact>> ListCategoryFactsAsync(int workspaceId, DateOnly fromReference, DateOnly toReference, CancellationToken ct = default)
    {
        var categories = await Context.Categories.AsNoTracking()
            .Where(c => c.WorkspaceId == workspaceId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        var rows = await DbSet.AsNoTracking()
            .Where(e => e.WorkspaceId == workspaceId
                        && e.Group!.Kind == EntryKind.Expense
                        && e.Month!.Reference >= fromReference && e.Month.Reference <= toReference)
            .Select(e => new { e.Id, e.CategoryId, e.Amount })
            .ToListAsync(ct);

        var purchasesByBill = (await Context.CardPurchases.AsNoTracking()
                .Where(p => p.Entry!.WorkspaceId == workspaceId
                            && p.Entry.Month!.Reference >= fromReference && p.Entry.Month.Reference <= toReference)
                .Select(p => new { p.EntryId, p.CategoryId, p.Amount })
                .ToListAsync(ct))
            .ToLookup(p => p.EntryId);

        string? NameOf(int? id) => id is int value && categories.TryGetValue(value, out var name) ? name : null;

        var facts = new List<CategoryFact>();
        foreach (var row in rows)
        {
            var purchases = purchasesByBill[row.Id].ToList();
            if (purchases.Count == 0)
            {
                facts.Add(new CategoryFact(row.CategoryId, NameOf(row.CategoryId), row.Amount));
                continue;
            }

            facts.AddRange(purchases.Select(p => new CategoryFact(p.CategoryId, NameOf(p.CategoryId), p.Amount)));
            var undetailed = row.Amount - purchases.Sum(p => p.Amount);
            if (undetailed > 0)
                facts.Add(new CategoryFact(row.CategoryId, NameOf(row.CategoryId), undetailed));
        }

        return facts;
    }

    public async Task<IReadOnlyList<InstallmentNoteFact>> ListInstallmentNotesAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.AsNoTracking()
            .Where(e => e.WorkspaceId == workspaceId
                        && e.InstallmentPlanId == null
                        && e.Group!.Kind == EntryKind.Expense
                        && e.Notes != null
                        && EF.Functions.ILike(e.Notes, "%parcela %/%"))
            .Select(e => new InstallmentNoteFact(e.Month!.Reference, e.Description, e.Group!.Name, e.Amount, e.PaidOn != null, e.Notes!))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DueReminderFact>> ListDueForRemindersAsync(
        IReadOnlyCollection<Guid> userIds, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var fromReference = new DateOnly(from.Year, from.Month, 1);
        var toReference = new DateOnly(to.Year, to.Month, 1);

        var rows = await (
                from e in DbSet.AsNoTracking()
                join m in Context.WorkspaceMembers.AsNoTracking() on e.WorkspaceId equals m.WorkspaceId
                join w in Context.Workspaces.AsNoTracking() on e.WorkspaceId equals w.Id
                where userIds.Contains(m.UserId)
                      && e.PaidOn == null
                      && e.DueDay != null
                      && e.Group!.Kind == EntryKind.Expense
                      && e.Month!.Reference >= fromReference && e.Month.Reference <= toReference
                select new { m.UserId, e.WorkspaceId, WorkspaceName = w.Name, e.Description, e.Amount, e.Month!.Reference, DueDay = e.DueDay!.Value })
            .ToListAsync(ct);

        // O vencimento é calculado aqui: dia 31 em mês de 30 dias cai no último dia.
        return rows
            .Select(r => new DueReminderFact(r.UserId, r.WorkspaceId, r.WorkspaceName, r.Description, r.Amount,
                new DateOnly(r.Reference.Year, r.Reference.Month, Math.Min(r.DueDay, DateTime.DaysInMonth(r.Reference.Year, r.Reference.Month)))))
            .Where(f => f.DueDate >= from && f.DueDate <= to)
            .ToList();
    }
}
