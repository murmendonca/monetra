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
    int? InstallmentTotal,
    int? CardId,
    decimal? DeclaredAmount,
    decimal? UndetailedAmount,
    IReadOnlyList<CardPurchaseResponse> Purchases,
    int? CategoryId,
    Guid? PaidBy,
    AuditResponse Audit)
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
        e.InstallmentPlan?.TotalInstallments,
        e.CardId,
        e.DeclaredAmount,
        e.UndetailedAmount,
        e.Purchases
            .OrderBy(p => p.PurchaseDate ?? DateOnly.MaxValue).ThenBy(p => p.Id)
            .Select(CardPurchaseResponse.From)
            .ToList(),
        e.CategoryId,
        e.PaidBy,
        AuditResponse.Of(e.CreatedBy, e.CreatedAt, e.UpdatedBy, e.UpdatedAt));
}

public record CardPurchaseResponse(
    int Id,
    string Description,
    decimal Amount,
    DateOnly? PurchaseDate,
    int? InstallmentPlanId,
    int? InstallmentNumber,
    int? InstallmentTotal,
    int? CategoryId,
    AuditResponse Audit)
{
    public static CardPurchaseResponse From(CardPurchase p) => new(
        p.Id, p.Description, p.Amount, p.PurchaseDate, p.InstallmentPlanId, p.InstallmentNumber, p.InstallmentPlan?.TotalInstallments, p.CategoryId,
        AuditResponse.Of(p.CreatedBy, p.CreatedAt, p.UpdatedBy, p.UpdatedAt));
}
