namespace Monetra.Application.Import;

/// <summary>Grupo de destino: os blocos da planilha. Os que faltarem no espaço são criados na importação.</summary>
public enum TargetGroup
{
    Income,
    Family,
    Taxes,
    Cards,
    Other,
    Cash
}

public static class TargetGroupNames
{
    public static string For(TargetGroup group) => group switch
    {
        TargetGroup.Income => "Entradas",
        TargetGroup.Family => "Fixos Família",
        TargetGroup.Taxes => "Impostos",
        TargetGroup.Cards => "Cartões",
        TargetGroup.Other => "Demais Despesas",
        TargetGroup.Cash => "Dinheiro",
        _ => throw new ArgumentOutOfRangeException(nameof(group))
    };
}

public record ParsedEntry(TargetGroup Group, string Description, decimal Amount, int? DueDay, bool Paid, string? Notes, string Cell);

public class ParsedMonth
{
    public required string SheetName { get; init; }
    public required int Year { get; init; }
    public required int Month { get; init; }
    public List<ParsedEntry> Entries { get; } = [];
    public List<string> Notes { get; } = [];
    public List<string> Warnings { get; } = [];

    /// <summary>Totais calculados pela própria planilha (células "Ganhos"/"Gastos"), para conferência.</summary>
    public decimal? SheetIncome { get; set; }
    public decimal? SheetExpense { get; set; }
}

public record SkippedSheet(string SheetName, string Reason);

public record ParseResult(IReadOnlyList<ParsedMonth> Months, IReadOnlyList<SkippedSheet> Skipped);
