using Monetra.Domain.Entities;

namespace Monetra.Application.Responses;

public record CardResponse(int Id, int GroupId, string Name, string? Holder, int DueDay, bool IsThirdParty, bool Active, int? ClosingDay)
{
    public static CardResponse From(Card c) => new(c.Id, c.GroupId, c.Name, c.Holder, c.DueDay, c.IsThirdParty, c.Active, c.ClosingDay);
}
