namespace Monetra.Application.Responses;

/// <summary>Um lançamento avulso que repete outro num mês seguinte.</summary>
public record FollowingCopyResponse(int EntryId, int Year, int Month, decimal Amount);
