using System.Text;
using Monetra.Application.Import;

namespace Monetra.Importer;

/// <summary>Relatório de conferência: total importado × total calculado pela planilha, mês a mês.</summary>
public static class Report
{
    public static string Build(string file, string workspace, IReadOnlyList<MonthImportResult> results, IReadOnlyList<SkippedSheet> skipped)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Importação da planilha — {DateTime.Now:dd/MM/yyyy HH:mm}");
        sb.AppendLine();
        sb.AppendLine($"- Arquivo: `{Path.GetFileName(file)}`");
        sb.AppendLine($"- Espaço: **{workspace}**");
        sb.AppendLine($"- Meses: {results.Count(r => r.Status != "já existia (pulado)")} importados, {results.Count(r => r.Status == "já existia (pulado)")} pulados");
        sb.AppendLine();
        sb.AppendLine("Diferenças vêm, em geral, das fórmulas de total da planilha que deixam linhas de fora (ex.: `SUM(B3:B4:B5:B6)`) ou de valores lançados fora dos blocos.");
        sb.AppendLine();
        sb.AppendLine("| Mês | Aba | Lanç. | Entradas importadas | Entradas planilha | Gastos importados | Gastos planilha | Dif. gastos | Situação |");
        sb.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---|");

        foreach (var r in results)
        {
            var p = r.Parsed;
            var diff = p.SheetExpense is decimal sheet && r.Entries > 0 ? r.Expense - sheet : (decimal?)null;
            var flag = diff is decimal d && Math.Abs(d) >= 0.01m ? " ⚠️" : "";
            sb.AppendLine($"| {p.Month:00}/{p.Year} | {p.SheetName} | {r.Entries} | {Money(r.Income)} | {Money(p.SheetIncome)} | {Money(r.Expense)} | {Money(p.SheetExpense)} | {Money(diff)}{flag} | {r.Status} |");
        }

        if (skipped.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Abas não importadas");
            foreach (var s in skipped)
                sb.AppendLine($"- `{s.SheetName}`: {s.Reason}");
        }

        var warnings = results.Where(r => r.Parsed.Warnings.Count > 0).ToList();
        if (warnings.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Avisos por mês");
            foreach (var r in warnings)
            {
                sb.AppendLine($"### {r.Parsed.SheetName}");
                foreach (var w in r.Parsed.Warnings)
                    sb.AppendLine($"- {w}");
            }
        }

        return sb.ToString();
    }

    private static string Money(decimal? value) => SpreadsheetReader.Money(value) ?? "—";
}
