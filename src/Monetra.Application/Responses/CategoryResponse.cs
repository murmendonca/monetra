using Monetra.Domain.Entities;

namespace Monetra.Application.Responses;

public record CategoryResponse(int Id, string Name, bool Active, AuditResponse Audit)
{
    public static CategoryResponse From(Category c) => new(c.Id, c.Name, c.Active, AuditResponse.Of(c.CreatedBy, c.CreatedAt, c.UpdatedBy, c.UpdatedAt));
}
