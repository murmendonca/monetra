using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;

namespace Monetra.Application.Import;

/// <summary>
/// Lê a planilha de gastos mensais no layout das abas mensais:
/// Entradas (A–B, acima dos blocos), e os blocos lado a lado a partir da linha "Gastos Fixos Familia":
/// Fixos Família (A–C), Impostos (E–G), Cartões (I–J) e Demais Despesas (L–O).
/// Pago = célula de valor em verde (cor de tema Accent6). Todo o resto vira pendente.
/// O que não se encaixa nos blocos vira anotação do mês.
/// </summary>
public static partial class SpreadsheetReader
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly HashSet<string> LegendWords = ["legendas", "amarelo", "verde", "vermelho", "rosé", "rose", "cinza"];

    [GeneratedRegex(@"(?<n>\d{1,3})\s*/{1,2}\s*(?<t>\d{1,3})")]
    private static partial Regex InstallmentPattern();

    [GeneratedRegex(@"\s*-\s*(venc(imento)?\.?\s*)?(dia\s*)?(?<d>\d{1,2})\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex CardDuePattern();

    public static ParseResult Read(XLWorkbook workbook)
    {
        var months = new List<ParsedMonth>();
        var skipped = new List<SkippedSheet>();

        foreach (var sheet in workbook.Worksheets)
        {
            var month = SheetName.Parse(sheet.Name, out var isCopy);
            if (month is null)
            {
                skipped.Add(new SkippedSheet(sheet.Name, "não é uma aba mensal"));
                continue;
            }

            if (isCopy)
            {
                skipped.Add(new SkippedSheet(sheet.Name, "cópia de aba (vale a aba sem número)"));
                continue;
            }

            if (months.Any(m => m.Year == month.Value.Year && m.Month == month.Value.Month))
            {
                skipped.Add(new SkippedSheet(sheet.Name, "mês repetido"));
                continue;
            }

            months.Add(ReadMonth(sheet, month.Value.Year, month.Value.Month));
        }

        return new ParseResult(months.OrderBy(m => m.Year).ThenBy(m => m.Month).ToList(), skipped);
    }

    public static ParsedMonth ReadMonth(IXLWorksheet sheet, int year, int month)
    {
        var result = new ParsedMonth { SheetName = sheet.Name, Year = year, Month = month };
        var consumed = new HashSet<string>();
        var headerRow = FindHeaderRow(sheet);

        if (headerRow is null)
        {
            result.Warnings.Add("linha \"Gastos Fixos Familia\" não encontrada: aba ignorada");
            return result;
        }

        ReadSheetTotals(sheet, result, consumed);
        ReadIncome(sheet, headerRow.Value, result, consumed);

        var blocks = FindBlocks(sheet, headerRow.Value);
        var lastBlockRow = headerRow.Value + 1;
        foreach (var (group, column) in blocks)
            lastBlockRow = Math.Max(lastBlockRow, ReadBlock(sheet, headerRow.Value, group, column, result, consumed));

        // Cabeçalhos e rótulos dos blocos.
        for (var row = 1; row <= headerRow.Value + 1; row++)
            foreach (var cell in sheet.Row(row).CellsUsed())
                if (cell.DataType == XLDataType.Text)
                    consumed.Add(cell.Address.ToString()!);

        ReadFooter(sheet, headerRow.Value, result, consumed);
        return result;
    }

    private static int? FindHeaderRow(IXLWorksheet sheet)
    {
        for (var row = 1; row <= 30; row++)
            if (Text(sheet.Cell(row, 1)).StartsWith("Gastos Fixos Fam", StringComparison.OrdinalIgnoreCase))
                return row;
        return null;
    }

    private static List<(TargetGroup Group, int Column)> FindBlocks(IXLWorksheet sheet, int headerRow)
    {
        var blocks = new List<(TargetGroup, int)>();
        foreach (var cell in sheet.Row(headerRow).CellsUsed())
        {
            var text = Text(cell);
            TargetGroup? group =
                text.StartsWith("Gastos Fixos Fam", StringComparison.OrdinalIgnoreCase) ? TargetGroup.Family :
                text.StartsWith("Gastos Fixos", StringComparison.OrdinalIgnoreCase) ? TargetGroup.Taxes :
                text.StartsWith("Cart", StringComparison.OrdinalIgnoreCase) ? TargetGroup.Cards :
                text.StartsWith("Demais", StringComparison.OrdinalIgnoreCase) ? TargetGroup.Other : null;

            if (group is not null)
                blocks.Add((group.Value, cell.Address.ColumnNumber));
        }
        return blocks;
    }

    /// <summary>Células "Ganhos/Salarios" e "Gastos" do resumo (coluna E rótulo, F valor calculado).</summary>
    private static void ReadSheetTotals(IXLWorksheet sheet, ParsedMonth result, HashSet<string> consumed)
    {
        for (var row = 2; row <= 8; row++)
        {
            var label = Text(sheet.Cell(row, 5));
            var valueCell = sheet.Cell(row, 6);
            if (label.Length == 0)
                continue;

            if (label.StartsWith("Ganhos", StringComparison.OrdinalIgnoreCase) || label.StartsWith("Salarios", StringComparison.OrdinalIgnoreCase))
                result.SheetIncome = Number(valueCell);
            else if (label.StartsWith("Gastos", StringComparison.OrdinalIgnoreCase))
                result.SheetExpense = Number(valueCell);

            consumed.Add(sheet.Cell(row, 5).Address.ToString()!);
            consumed.Add(valueCell.Address.ToString()!);
        }
    }

    private static void ReadIncome(IXLWorksheet sheet, int headerRow, ParsedMonth result, HashSet<string> consumed)
    {
        for (var row = 2; row < headerRow; row++)
        {
            var nameCell = sheet.Cell(row, 1);
            var valueCell = sheet.Cell(row, 2);
            var name = Text(nameCell);
            if (name.Equals("Entradas", StringComparison.OrdinalIgnoreCase))
                continue;

            AddEntry(result, TargetGroup.Income, nameCell, valueCell, dueCell: null, installmentCell: null, consumed);
        }
    }

    /// <summary>Lê um bloco até a linha "Final ...". Retorna a última linha usada.</summary>
    private static int ReadBlock(IXLWorksheet sheet, int headerRow, TargetGroup group, int column, ParsedMonth result, HashSet<string> consumed)
    {
        // Colunas auxiliares pelo rótulo da linha de títulos ("Venc - Dia", "Parcela").
        int? dueColumn = null, installmentColumn = null;
        for (var offset = 2; offset <= 3; offset++)
        {
            var label = Text(sheet.Cell(headerRow + 1, column + offset));
            if (label.StartsWith("Venc", StringComparison.OrdinalIgnoreCase)) dueColumn ??= column + offset;
            else if (label.StartsWith("Parcela", StringComparison.OrdinalIgnoreCase)) installmentColumn ??= column + offset;
        }

        var lastRow = headerRow + 1;
        for (var row = headerRow + 2; row <= headerRow + 60; row++)
        {
            var nameCell = sheet.Cell(row, column);
            if (Text(nameCell).StartsWith("Final", StringComparison.OrdinalIgnoreCase))
            {
                consumed.Add(nameCell.Address.ToString()!);
                consumed.Add(sheet.Cell(row, column + 1).Address.ToString()!);
                return row;
            }

            if (AddEntry(result, group, nameCell, sheet.Cell(row, column + 1),
                    dueColumn is int d ? sheet.Cell(row, d) : null,
                    installmentColumn is int i ? sheet.Cell(row, i) : null, consumed))
                lastRow = row;
        }

        result.Warnings.Add($"bloco {TargetGroupNames.For(group)} sem linha \"Final\": lido até a linha {lastRow}");
        return lastRow;
    }

    private static bool AddEntry(ParsedMonth result, TargetGroup group, IXLCell nameCell, IXLCell valueCell,
        IXLCell? dueCell, IXLCell? installmentCell, HashSet<string> consumed)
    {
        var name = Text(nameCell);
        var hasValue = !valueCell.IsEmpty();
        if (name.Length == 0 && !hasValue)
            return false;

        consumed.Add(nameCell.Address.ToString()!);
        consumed.Add(valueCell.Address.ToString()!);
        if (dueCell is not null) consumed.Add(dueCell.Address.ToString()!);
        if (installmentCell is not null) consumed.Add(installmentCell.Address.ToString()!);

        // Fórmula na coluna de nome é conta solta de conferência, não lançamento.
        if (nameCell.HasFormula)
            return true;

        // Valor calculado por fórmula numa linha de lançamento: usa o resultado e registra de onde veio.
        var fromFormula = valueCell.HasFormula;
        var amount = Number(valueCell);
        if (amount is null)
        {
            if (hasValue)
                result.Notes.Add($"{name}: {Text(valueCell)}");
            else
                result.Warnings.Add($"{nameCell.Address}: \"{name}\" sem valor (não importado)");
            return true;
        }

        if (amount < 0)
        {
            result.Warnings.Add($"{valueCell.Address}: valor negativo {Money(amount)} em \"{name}\" (não importado)");
            return true;
        }

        var description = name.Length > 0 ? name : "(sem descrição)";
        if (name.Length == 0)
            result.Warnings.Add($"{valueCell.Address}: valor {Money(amount)} sem descrição");

        int? dueDay = null;
        var notes = new List<string>();
        if (fromFormula)
            notes.Add("valor calculado por fórmula na planilha");

        if (group == TargetGroup.Cards && CardDuePattern().Match(description) is { Success: true } cardDue)
        {
            dueDay = ValidDay(int.Parse(cardDue.Groups["d"].Value, CultureInfo.InvariantCulture));
            description = description[..cardDue.Index].Trim();
        }

        if (dueCell is not null && !dueCell.IsEmpty())
        {
            var dueNumber = Number(dueCell);
            if (dueNumber is decimal n && n == decimal.Truncate(n))
                dueDay = ValidDay((int)n) ?? dueDay;
            else
                ReadInstallmentText(Text(dueCell), notes, ref dueDay);
        }

        if (installmentCell is not null && !installmentCell.IsEmpty())
            ReadInstallmentText(Text(installmentCell), notes, ref dueDay);

        // "Nelson 7//12" → "Nelson 7/12"
        description = description.Replace("//", "/");

        result.Entries.Add(new ParsedEntry(group, Truncate(description, 120), decimal.Round(amount.Value, 2), dueDay,
            IsPaid(valueCell) || IsPaid(nameCell), notes.Count > 0 ? string.Join(" · ", notes) : null,
            valueCell.Address.ToString()!));
        return true;
    }

    /// <summary>"2//48" → "parcela 2/48"; "4//5 - 10" → parcela 4/5 e vencimento dia 10.</summary>
    private static void ReadInstallmentText(string text, List<string> notes, ref int? dueDay)
    {
        if (text.Length == 0)
            return;

        var installment = InstallmentPattern().Match(text);
        if (installment.Success)
        {
            notes.Add($"parcela {installment.Groups["n"].Value}/{installment.Groups["t"].Value}");
            var rest = text[(installment.Index + installment.Length)..];
            var due = Regex.Match(rest, @"(\d{1,2})");
            if (due.Success)
                dueDay = ValidDay(int.Parse(due.Value, CultureInfo.InvariantCulture)) ?? dueDay;
        }
        else
        {
            notes.Add(text);
        }
    }

    /// <summary>
    /// Tudo abaixo dos blocos: "Valor gasto em dinheiro" vira lançamento do grupo Dinheiro; "Outros me devendo"
    /// e o restante (anotações, simulações, colunas extras) viram anotações do mês. Legenda de cores é ignorada.
    /// </summary>
    private static void ReadFooter(IXLWorksheet sheet, int headerRow, ParsedMonth result, HashSet<string> consumed)
    {
        var used = sheet.RangeUsed();
        if (used is null)
            return;

        // Dinheiro: rótulo "Valor gasto em dinheiro"; abaixo, valor na coluna do rótulo e descrição na seguinte.
        foreach (var label in sheet.CellsUsed(c => Text(c).StartsWith("Valor gasto em dinheiro", StringComparison.OrdinalIgnoreCase)))
        {
            consumed.Add(label.Address.ToString()!);
            var column = label.Address.ColumnNumber;
            for (var row = label.Address.RowNumber + 1; row <= used.LastRow().RowNumber(); row++)
            {
                var valueCell = sheet.Cell(row, column);
                var descCell = sheet.Cell(row, column + 1);
                if (valueCell.IsEmpty() && descCell.IsEmpty()) continue;
                if (valueCell.HasFormula) { consumed.Add(valueCell.Address.ToString()!); continue; }
                if (Number(valueCell) is null) break;
                AddEntry(result, TargetGroup.Cash, descCell, valueCell, null, null, consumed);
            }
        }

        // A receber: ainda não existe no Monetra, então vai para as anotações.
        foreach (var label in sheet.CellsUsed(c => Text(c).StartsWith("Outros me devendo", StringComparison.OrdinalIgnoreCase)))
        {
            consumed.Add(label.Address.ToString()!);
            var column = label.Address.ColumnNumber;
            var lines = new List<string>();
            for (var row = label.Address.RowNumber + 1; row <= used.LastRow().RowNumber(); row++)
            {
                var nameCell = sheet.Cell(row, column);
                var valueCell = sheet.Cell(row, column + 1);
                if (nameCell.IsEmpty() && valueCell.IsEmpty()) continue;
                consumed.Add(nameCell.Address.ToString()!);
                consumed.Add(valueCell.Address.ToString()!);
                if (Text(nameCell).StartsWith("Final", StringComparison.OrdinalIgnoreCase) || valueCell.HasFormula) continue;
                lines.Add($"{Text(nameCell).Replace("//", "/")}: {Money(Number(valueCell)) ?? Text(valueCell)}");
            }
            if (lines.Count > 0)
                result.Notes.Add("A receber (outros me devendo): " + string.Join("; ", lines));
        }

        // Legenda de cores.
        foreach (var cell in sheet.CellsUsed(c => LegendWords.Contains(Text(c).ToLowerInvariant())))
        {
            consumed.Add(cell.Address.ToString()!);
            consumed.Add(cell.CellRight().Address.ToString()!);
        }

        // O que sobrou, linha a linha.
        foreach (var row in sheet.RowsUsed())
        {
            var parts = row.CellsUsed()
                .Where(c => !consumed.Contains(c.Address.ToString()!) && !c.HasFormula)
                .Select(c => Number(c) is decimal n && c.DataType == XLDataType.Number ? Money(n)! : Text(c))
                .Where(t => t.Length > 0)
                .ToList();

            if (parts.Count > 0)
                result.Notes.Add(string.Join(" · ", parts));
        }
    }

    private static bool IsPaid(IXLCell cell)
    {
        var fill = cell.Style.Fill;
        if (fill.PatternType == XLFillPatternValues.None)
            return false;

        var color = fill.BackgroundColor;
        return color.ColorType == XLColorType.Theme && color.ThemeColor == XLThemeColor.Accent6;
    }

    private static int? ValidDay(int day) => day is >= 1 and <= 31 ? day : null;

    private static string Text(IXLCell cell)
    {
        if (cell.IsEmpty()) return string.Empty;
        return (cell.HasFormula ? cell.CachedValue.ToString(PtBr) : cell.GetFormattedString())?.Trim() ?? string.Empty;
    }

    private static decimal? Number(IXLCell cell)
    {
        var value = cell.HasFormula ? cell.CachedValue : cell.Value;
        if (value.IsNumber) return (decimal)value.GetNumber();
        if (value.IsText && decimal.TryParse(value.GetText().Replace("R$", "").Trim(), NumberStyles.Number, PtBr, out var parsed)) return parsed;
        return null;
    }

    public static string? Money(decimal? value) => value?.ToString("C", PtBr);

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max];
}
