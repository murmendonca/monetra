using Monetra.Domain.Entities;
using Monetra.Domain.Enums;

namespace Monetra.Application.Responses;

public record EntryResponse(
    int Id,
    int GroupId,
    EntryKind Kind,
    string Description,
    decimal Amount,
    int? DueDay,
    DateOnly? DueDate,
    EntryStatus Status,
    DateOnly? PaidOn,
    string? Notes,
    int? RecurrenceId,
    int? InstallmentPlanId,
    int? InstallmentNumber,
    int? InstallmentTotal)
{
    public static EntryResponse From(Entry e, DateOnly today) => new(
        e.Id,
        e.GroupId,
        e.Group!.Kind,
        e.Description,
        e.Amount,
        e.DueDay,
        e.DueDay is int day ? e.Month!.DueDateFor(day) : null,
        e.StatusOn(today),
        e.PaidOn,
        e.Notes,
        e.RecurrenceId,
        e.InstallmentPlanId,
        e.InstallmentNumber,
        e.InstallmentPlan?.TotalInstallments);
}
