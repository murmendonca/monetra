using Monetra.Domain.Entities;
using Monetra.Domain.Enums;

namespace Monetra.Application.Responses;

public record GroupResponse(int Id, string Name, EntryKind Kind, int SortOrder, bool Active)
{
    public static GroupResponse From(Group g) => new(g.Id, g.Name, g.Kind, g.SortOrder, g.Active);
}
