using Monetra.Domain.Entities;
using Monetra.Domain.Enums;

namespace Monetra.Application.Responses;

public record RecurrenceResponse(
    int Id,
    int GroupId,
    string GroupName,
    EntryKind Kind,
    string Description,
    decimal Amount,
    int? DueDay,
    string? Notes,
    int StartYear,
    int StartMonth,
    int? EndYear,
    int? EndMonth,
    bool Active,
    int? CategoryId,
    AuditResponse Audit)
{
    public static RecurrenceResponse From(Recurrence r, DateOnly currentMonth) => new(
        r.Id, r.GroupId, r.Group!.Name, r.Group.Kind, r.Description, r.Amount, r.DueDay, r.Notes,
        r.StartMonth.Year, r.StartMonth.Month, r.EndMonth?.Year, r.EndMonth?.Month,
        Active: r.EndMonth is null || r.EndMonth >= currentMonth,
        r.CategoryId,
        AuditResponse.Of(r.CreatedBy, r.CreatedAt, r.UpdatedBy, r.UpdatedAt));
}
