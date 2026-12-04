using Monetra.Application.Import;

namespace Monetra.Application.Commands.Import;

internal static class SpreadsheetImportStatus
{
    public const string New = "new";
    public const string Exists = "exists";
    public const string Closed = "closed";
    public const string Empty = "empty";

    /// <param name="existing">Meses do espaço: referência → fechado.</param>
    /// <summary>Mês depois do mês atual (no fuso de São Paulo).</summary>
    public static bool IsFuture(ParsedMonth parsed, DateOnly today) =>
        new DateOnly(parsed.Year, parsed.Month, 1) > new DateOnly(today.Year, today.Month, 1);

    public static string For(ParsedMonth parsed, IReadOnlyDictionary<DateOnly, bool> existing)
    {
        if (parsed.Entries.Count == 0)
            return Empty;

        return existing.TryGetValue(new DateOnly(parsed.Year, parsed.Month, 1), out var closed)
            ? closed ? Closed : Exists
            : New;
    }
}
