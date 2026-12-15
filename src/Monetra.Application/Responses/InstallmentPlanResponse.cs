using Monetra.Domain.Entities;
using Monetra.Domain.Enums;

namespace Monetra.Application.Responses;

public record InstallmentPlanResponse(
    int Id,
    int GroupId,
    string GroupName,
    EntryKind Kind,
    string Description,
    decimal InstallmentAmount,
    IReadOnlyList<decimal>? InstallmentAmounts,
    int TotalInstallments,
    int FirstInstallmentNumber,
    int FirstYear,
    int FirstMonth,
    int LastYear,
    int LastMonth,
    int? DueDay,
    string? Notes,
    int PaidInstallments,
    int RemainingInstallments,
    decimal RemainingAmount,
    bool EndedEarly,
    bool Finished,
    int? CardId,
    string? CardName,
    int? CategoryId,
    AuditResponse Audit)
{
    /// <param name="paidInApp">Parcelas pagas registradas no Monetra.</param>
    public static InstallmentPlanResponse From(InstallmentPlan p, int paidInApp, DateOnly currentMonth)
    {
        // Parcelas anteriores à primeira cadastrada (ex.: começou na 3/10) já contam como pagas.
        var lastNumber = p.InstallmentNumberFor(p.LastMonth) ?? p.FirstInstallmentNumber - 1;
        var paid = Math.Min(p.FirstInstallmentNumber - 1 + paidInApp, lastNumber);
        var remaining = Math.Max(lastNumber - paid, 0);
        var remainingAmount = Enumerable.Range(paid + 1, remaining).Sum(p.AmountFor);

        return new InstallmentPlanResponse(
            p.Id, p.GroupId, p.Group!.Name, p.Group.Kind, p.Description, p.InstallmentAmount, p.InstallmentAmounts,
            p.TotalInstallments, p.FirstInstallmentNumber,
            p.FirstMonth.Year, p.FirstMonth.Month, p.LastMonth.Year, p.LastMonth.Month,
            p.DueDay, p.Notes, paid, remaining, remainingAmount,
            EndedEarly: p.EndedAfterMonth is not null,
            Finished: p.IsFinished(currentMonth),
            p.CardId,
            p.Card?.Name,
            p.CategoryId,
            AuditResponse.Of(p.CreatedBy, p.CreatedAt, p.UpdatedBy, p.UpdatedAt));
    }
}
