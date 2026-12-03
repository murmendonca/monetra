using Monetra.Domain.Entities;

namespace Monetra.Application.Responses;

public record CategoryResponse(int Id, string Name, bool Active)
{
    public static CategoryResponse From(Category c) => new(c.Id, c.Name, c.Active);
}
