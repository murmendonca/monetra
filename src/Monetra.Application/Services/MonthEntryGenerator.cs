using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;

namespace Monetra.Application.Services;

public class MonthEntryGenerator(
    IRecurrenceRepository recurrenceRepository,
    IInstallmentPlanRepository installmentPlanRepository,
    ICardRepository cardRepository,
    IMonthRepository monthRepository) : IMonthEntryGenerator
{
    public async Task ApplyTemplatesAsync(Month month, Guid userId, CancellationToken ct = default)
    {
        // Faturas primeiro: as compras parceladas no cartão entram dentro delas.
        foreach (var card in await cardRepository.ListActiveAsync(month.WorkspaceId, ct))
            month.ApplyCard(card, userId);

        foreach (var recurrence in await recurrenceRepository.ListApplicableAsync(month.WorkspaceId, month.Reference, ct))
            month.ApplyRecurrence(recurrence, userId);

        foreach (var plan in await installmentPlanRepository.ListStartedByAsync(month.WorkspaceId, month.Reference, ct))
            month.ApplyInstallment(plan, userId);
    }

    public async Task<int> ApplyToOpenMonthsAsync(Recurrence recurrence, Guid userId, CancellationToken ct = default)
    {
        var months = await monthRepository.ListOpenFromAsync(recurrence.WorkspaceId, recurrence.StartMonth, ct);
        return months.Count(m => m.ApplyRecurrence(recurrence, userId));
    }

    public async Task<int> ApplyToOpenMonthsAsync(InstallmentPlan plan, Guid userId, CancellationToken ct = default)
    {
        var months = await monthRepository.ListOpenFromAsync(plan.WorkspaceId, plan.FirstMonth, ct);
        return months.Count(m => m.ApplyInstallment(plan, userId));
    }

    public async Task<IReadOnlyList<Entry>> PendingEntriesAsync(Recurrence recurrence, DateOnly from, CancellationToken ct = default)
    {
        var months = await monthRepository.ListOpenFromAsync(recurrence.WorkspaceId, from, ct);
        return months.SelectMany(m => m.Entries).Where(e => e.RecurrenceId == recurrence.Id && !e.IsPaid).ToList();
    }

    public async Task<IReadOnlyList<Entry>> PendingEntriesAsync(InstallmentPlan plan, DateOnly from, CancellationToken ct = default)
    {
        var months = await monthRepository.ListOpenFromAsync(plan.WorkspaceId, from, ct);
        return months.SelectMany(m => m.Entries).Where(e => e.InstallmentPlanId == plan.Id && !e.IsPaid).ToList();
    }

    public async Task<IReadOnlyList<Entry>> FitToPlanEndAsync(InstallmentPlan plan, Guid userId, CancellationToken ct = default)
    {
        var toRemove = new List<Entry>();
        foreach (var month in await monthRepository.ListOpenFromAsync(plan.WorkspaceId, plan.FirstMonth, ct))
        {
            if (month.Reference <= plan.LastMonth)
            {
                month.ApplyInstallment(plan, userId);
                continue;
            }

            toRemove.AddRange(month.Entries.Where(e => e.InstallmentPlanId == plan.Id && !e.IsPaid));
            foreach (var bill in month.Entries.Where(e => e.IsCardBill && !e.IsPaid))
                foreach (var purchase in bill.Purchases.Where(p => p.InstallmentPlanId == plan.Id).ToList())
                    bill.RemovePurchase(purchase, userId);
        }

        return toRemove;
    }

    public async Task<int> ApplyToOpenMonthsAsync(Card card, DateOnly from, Guid userId, CancellationToken ct = default)
    {
        var months = await monthRepository.ListOpenFromAsync(card.WorkspaceId, from, ct);
        return months.Count(m => m.ApplyCard(card, userId));
    }

    public async Task<IReadOnlyList<Entry>> PendingBillsAsync(Card card, DateOnly from, CancellationToken ct = default)
    {
        var months = await monthRepository.ListOpenFromAsync(card.WorkspaceId, from, ct);
        return months.SelectMany(m => m.Entries).Where(e => e.CardId == card.Id && !e.IsPaid).ToList();
    }
}
