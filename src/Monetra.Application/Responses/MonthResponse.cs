using Monetra.Domain.Entities;
using Monetra.Domain.Enums;

namespace Monetra.Application.Responses;

/// <summary>Visão de um mês: se ainda não foi aberto, <see cref="Detail"/> vem nulo.</summary>
public record MonthViewResponse(int Year, int Month, bool Opened, bool PreviousOpened, MonthDetailResponse? Detail);

public record MonthDetailResponse(
    int Id,
    int Year,
    int Month,
    IReadOnlyList<MonthNoteResponse> Notes,
    DateTime? ClosedAt,
    IReadOnlyList<EntryResponse> Entries,
    MonthSummaryResponse Summary)
{
    public static MonthDetailResponse From(Month month, DateOnly today)
    {
        var entries = month.Entries
            .OrderBy(e => e.Group!.SortOrder)
            .ThenBy(e => e.DueDay ?? 99)
            .ThenBy(e => e.Description)
            .Select(e => EntryResponse.From(e, today))
            .ToList();

        return new MonthDetailResponse(
            month.Id, month.Reference.Year, month.Reference.Month,
            month.Notes.OrderBy(n => n.CreatedAt).ThenBy(n => n.Id).Select(MonthNoteResponse.From).ToList(),
            month.ClosedAt,
            entries, MonthSummaryResponse.From(month, entries));
    }
}

public record MonthNoteResponse(int Id, string? Title, string Content, DateTime UpdatedAt, AuditResponse Audit)
{
    public static MonthNoteResponse From(MonthNote note) => new(note.Id, note.Title, note.Content, note.UpdatedAt, AuditResponse.Of(note.CreatedBy, note.CreatedAt, note.UpdatedBy, note.UpdatedAt));
}

public record GroupTotalResponse(int GroupId, string Name, EntryKind Kind, decimal Total, decimal Paid);

public record MonthSummaryResponse(
    decimal TotalIncome,
    decimal ReceivedIncome,
    decimal TotalExpense,
    decimal PaidExpense,
    decimal PendingExpense,
    decimal OverdueExpense,
    int OverdueCount,
    decimal Balance,
    IReadOnlyList<GroupTotalResponse> Groups,
    decimal TotalReserve,
    decimal SavedReserve)
{
    public static MonthSummaryResponse From(Month month, IReadOnlyList<EntryResponse> entries)
    {
        var income = entries.Where(e => e.Kind == EntryKind.Income).ToList();
        var expense = entries.Where(e => e.Kind == EntryKind.Expense).ToList();
        // Reserva não é gasto, mas sai do caixa: entra no saldo (o que sobra depois de guardar), não em "Saídas".
        var reserve = entries.Where(e => e.Kind == EntryKind.Reserve).ToList();
        var totalReserve = reserve.Sum(e => e.Amount);

        var groups = month.Entries
            .GroupBy(e => e.Group!)
            .OrderBy(g => g.Key.SortOrder)
            .Select(g => new GroupTotalResponse(
                g.Key.Id, g.Key.Name, g.Key.Kind,
                g.Sum(e => e.Amount),
                g.Where(e => e.IsPaid).Sum(e => e.Amount)))
            .ToList();

        var totalIncome = income.Sum(e => e.Amount);
        var totalExpense = expense.Sum(e => e.Amount);

        return new MonthSummaryResponse(
            totalIncome,
            income.Where(e => e.Status == EntryStatus.Paid).Sum(e => e.Amount),
            totalExpense,
            expense.Where(e => e.Status == EntryStatus.Paid).Sum(e => e.Amount),
            expense.Where(e => e.Status == EntryStatus.Pending).Sum(e => e.Amount),
            expense.Where(e => e.Status == EntryStatus.Overdue).Sum(e => e.Amount),
            expense.Count(e => e.Status == EntryStatus.Overdue),
            totalIncome - totalExpense - totalReserve,
            groups,
            totalReserve,
            reserve.Where(e => e.Status == EntryStatus.Paid).Sum(e => e.Amount));
    }
}
