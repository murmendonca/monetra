using Monetra.Domain.Entities;

namespace Monetra.Application.Import;

/// <summary>Monta o mês do Monetra a partir de uma aba lida da planilha: lançamentos (pagos ou não) e anotações.</summary>
public static class SpreadsheetMonthBuilder
{
    private const string ReceivablePrefix = "A receber (outros me devendo): ";

    /// <param name="groupFor">Grupo do espaço que recebe os lançamentos de cada bloco da planilha.</param>
    public static Month Build(ParsedMonth parsed, int workspaceId, Func<TargetGroup, Group> groupFor, Guid userId)
    {
        var month = new Month(workspaceId, parsed.Year, parsed.Month);

        foreach (var item in parsed.Entries)
        {
            var entry = month.ImportEntry(groupFor(item.Group), item.Description, item.Amount, item.DueDay, item.Notes, userId);
            if (item.Paid)
                entry.MarkPaid(item.DueDay is int day ? month.DueDateFor(day) : month.Reference, userId);
        }

        foreach (var (title, content) in BuildNotes(parsed))
            month.AddNote(title, content, userId);

        return month;
    }

    public static decimal Income(ParsedMonth parsed) => parsed.Entries.Where(e => e.Group == TargetGroup.Income).Sum(e => e.Amount);

    public static decimal Expense(ParsedMonth parsed) => parsed.Entries.Where(e => e.Group != TargetGroup.Income).Sum(e => e.Amount);

    /// <summary>
    /// "Outros me devendo" vira uma anotação própria; o resto das anotações soltas da aba vira outra, uma linha por item.
    /// </summary>
    private static IEnumerable<(string? Title, string Content)> BuildNotes(ParsedMonth parsed)
    {
        var loose = parsed.Notes.Where(n => !n.StartsWith(ReceivablePrefix, StringComparison.Ordinal)).ToList();
        if (loose.Count > 0)
            yield return ("Anotações da planilha", Fit($"Importado da aba \"{parsed.SheetName}\".\n- " + string.Join("\n- ", loose)));

        foreach (var receivable in parsed.Notes.Where(n => n.StartsWith(ReceivablePrefix, StringComparison.Ordinal)))
            yield return ("Outros me devendo", Fit("- " + string.Join("\n- ", receivable[ReceivablePrefix.Length..].Split("; "))));
    }

    private static string Fit(string text) =>
        text.Length <= MonthNote.ContentMaxLength ? text : text[..(MonthNote.ContentMaxLength - 1)] + "…";
}
