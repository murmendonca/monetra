using Monetra.Domain.Entities;

namespace Monetra.Application.Responses;

/// <summary>Par de nomes marcado como "não é repetido".</summary>
public record DuplicateDismissalResponse(int Id, string Key)
{
    public static DuplicateDismissalResponse From(DuplicateDismissal d) => new(d.Id, d.Key);
}
