using Monetra.Domain.Entities;
using Monetra.Domain.Enums;

namespace Monetra.Application.Responses;

public record GroupResponse(int Id, string Name, EntryKind Kind, int SortOrder, bool Active, AuditResponse Audit)
{
    public static GroupResponse From(Group g) => new(g.Id, g.Name, g.Kind, g.SortOrder, g.Active, AuditResponse.Of(g.CreatedBy, g.CreatedAt, g.UpdatedBy, g.UpdatedAt));
}
