namespace Monetra.Application.Responses;

/// <summary>
/// Situação de cada mês da planilha frente ao espaço:
/// "new" (ainda não existe), "exists" (já existe: pulado, ou substituído se pedido), "closed" (mês fechado, nunca é alterado), "empty" (aba sem lançamentos).
/// <c>Future</c>: mês depois do atual (fica de fora quando a importação vai só até o mês atual).
/// </summary>
public record SpreadsheetMonthPreview(
    int Year,
    int Month,
    string SheetName,
    int Entries,
    decimal Income,
    decimal Expense,
    decimal? SheetIncome,
    decimal? SheetExpense,
    string Status,
    bool Future,
    IReadOnlyList<string> Warnings);

public record SpreadsheetSkippedSheet(string SheetName, string Reason);

public record SpreadsheetImportPreviewResponse(IReadOnlyList<SpreadsheetMonthPreview> Months, IReadOnlyList<SpreadsheetSkippedSheet> SkippedSheets);

/// <summary>Resultado por mês: "imported", "replaced" ou "skipped" (com o motivo).</summary>
public record SpreadsheetMonthResult(int Year, int Month, string Status, string? Reason, int Entries);

public record SpreadsheetImportResponse(int Imported, int Replaced, int Skipped, IReadOnlyList<SpreadsheetMonthResult> Months);
