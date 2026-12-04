using ClosedXML.Excel;
using Monetra.Application.Import;

namespace Monetra.UnitTests.Importer;

/// <summary>Testes com uma planilha sintética no mesmo layout da planilha real (dados fictícios).</summary>
public class SpreadsheetReaderTests
{
    private static readonly XLColor Green = XLColor.FromTheme(XLThemeColor.Accent6);
    private static readonly XLColor Yellow = XLColor.Yellow;

    internal static XLWorkbook BuildWorkbook()
    {
        var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("NOVEMBRO 2026");

        ws.Cell("A1").Value = "ABRIL"; // a planilha real tem "ABRIL" em todas as abas
        ws.Cell("A2").Value = "Entradas"; ws.Cell("B2").Value = "Valor";
        ws.Cell("A3").Value = "Empresa X"; ws.Cell("B3").Value = 8000; ws.Cell("B3").Style.Fill.BackgroundColor = Green;
        ws.Cell("A4").Value = "Freela"; ws.Cell("B4").Value = 1500.5;
        ws.Cell("A5").Value = "Fulano 3//10"; ws.Cell("B5").Value = 300;
        ws.Cell("E4").Value = "Ganhos"; ws.Cell("F4").FormulaA1 = "SUM(B3:B5)";
        ws.Cell("E5").Value = "Gastos"; ws.Cell("F5").FormulaA1 = "SUM(B14,F14,J14,M14)";

        ws.Cell("A9").Value = "Gastos Fixos Familia"; ws.Cell("E9").Value = "Gastos Fixos Impostos";
        ws.Cell("I9").Value = "Cartões"; ws.Cell("L9").Value = "Demais Despesas";
        ws.Cell("A10").Value = "Nome"; ws.Cell("B10").Value = "Valor"; ws.Cell("C10").Value = "Venc - Dia";
        ws.Cell("E10").Value = "Nome"; ws.Cell("F10").Value = "Valor"; ws.Cell("G10").Value = "Parcela";
        ws.Cell("I10").Value = "Nome"; ws.Cell("J10").Value = "Valor";
        ws.Cell("L10").Value = "Nome"; ws.Cell("M10").Value = "Valor"; ws.Cell("N10").Value = "Parcela";

        ws.Cell("A11").Value = "Aluguel"; ws.Cell("B11").Value = 2200; ws.Cell("C11").Value = 10; ws.Cell("B11").Style.Fill.BackgroundColor = Green;
        ws.Cell("A12").Value = "Luz"; ws.Cell("B12").Value = 220.37; ws.Cell("C12").Value = 15; ws.Cell("B12").Style.Fill.BackgroundColor = Yellow;
        ws.Cell("A13").Value = "Sol"; // sem valor: não importa
        ws.Cell("A14").Value = "Final Gastos Familia"; ws.Cell("B14").FormulaA1 = "SUM(B11:B13)";

        ws.Cell("E11").Value = "Imposto"; ws.Cell("F11").Value = 650; ws.Cell("G11").Value = "4//5 - 20";
        ws.Cell("E14").Value = "Final Gastos Impostos"; ws.Cell("F14").FormulaA1 = "SUM(F11:F13)";

        ws.Cell("I11").Value = "Cartão A - Venc 06"; ws.Cell("J11").Value = 1200;
        ws.Cell("I12").Value = "Loja - 13"; ws.Cell("J12").Value = 80;
        ws.Cell("I14").Value = "Final Cartões"; ws.Cell("J14").FormulaA1 = "SUM(J11:J13)";

        ws.Cell("L11").Value = "Empréstimo"; ws.Cell("M11").Value = 500; ws.Cell("N11").Value = "6//10";
        ws.Cell("L12").Value = "Total parcial"; ws.Cell("M12").FormulaA1 = "M11*2";
        ws.Cell("L14").Value = "Final Demais Despesas"; ws.Cell("M14").FormulaA1 = "SUM(M11:M13)";

        ws.Cell("A28").Value = "Anotações";
        ws.Cell("A29").Value = "Passar saldo para o cartão novo"; ws.Cell("B29").Value = 5000;
        ws.Cell("I31").Value = "Outros me devendo";
        ws.Cell("I32").Value = "Beltrano 2//3"; ws.Cell("J32").Value = 170;
        ws.Cell("L31").Value = "Valor gasto em dinheiro";
        ws.Cell("L32").Value = 35; ws.Cell("M32").Value = "Pastel";
        ws.Cell("A42").Value = "Legendas"; ws.Cell("A43").Value = "Verde"; ws.Cell("B43").Value = "Valor a receber";

        wb.AddWorksheet("NOVEMBRO 2026 (2)");
        wb.AddWorksheet("Planilha1");
        wb.AddWorksheet("ABRIL");
        wb.Worksheet("ABRIL").Cell("A9").Value = "Gastos Fixos Familia";

        wb.RecalculateAllFormulas();
        return wb;
    }

    private static ParsedMonth November() =>
        SpreadsheetReader.Read(BuildWorkbook()).Months.Single(m => m is { Year: 2026, Month: 11 });

    [Theory(DisplayName = "Nome da aba vira ano/mês; abas sem ano são de 2023")]
    [InlineData("JANEIRO 2024", 2024, 1)]
    [InlineData("MARÇO 2026", 2026, 3)]
    [InlineData("MARCO 2025", 2025, 3)]
    [InlineData("ABRIL", 2023, 4)]
    [InlineData(" dezembro 2026 ", 2026, 12)]
    public void SheetName_Parses(string name, int year, int month)
    {
        Assert.Equal((year, month), SheetName.Parse(name, out var isCopy));
        Assert.False(isCopy);
    }

    [Fact(DisplayName = "Cópias de aba e abas não mensais são ignoradas")]
    public void Skips_CopiesAndOtherSheets()
    {
        var result = SpreadsheetReader.Read(BuildWorkbook());

        Assert.Contains(result.Skipped, s => s.SheetName == "NOVEMBRO 2026 (2)");
        Assert.Contains(result.Skipped, s => s.SheetName == "Planilha1");
        Assert.Contains(result.Months, m => m is { Year: 2023, Month: 4 });
    }

    [Fact(DisplayName = "Entradas e blocos viram lançamentos nos grupos certos")]
    public void Reads_Blocks()
    {
        var month = November();

        Assert.Equal(3, month.Entries.Count(e => e.Group == TargetGroup.Income));
        Assert.Contains(month.Entries, e => e is { Group: TargetGroup.Income, Description: "Fulano 3/10", Amount: 300 });
        Assert.Contains(month.Entries, e => e is { Group: TargetGroup.Family, Description: "Aluguel", Amount: 2200, DueDay: 10 });
        Assert.DoesNotContain(month.Entries, e => e.Description == "Sol");
        Assert.Contains(month.Warnings, w => w.Contains("Sol"));
    }

    [Fact(DisplayName = "Só verde é pago; amarelo e sem cor ficam pendentes")]
    public void Reads_PaidByGreen()
    {
        var month = November();

        Assert.True(month.Entries.Single(e => e.Description == "Aluguel").Paid);
        Assert.True(month.Entries.Single(e => e.Description == "Empresa X").Paid);
        Assert.False(month.Entries.Single(e => e.Description == "Luz").Paid);
        Assert.False(month.Entries.Single(e => e.Description == "Freela").Paid);
    }

    [Fact(DisplayName = "Parcela e vencimento são lidos do texto (\"4//5 - 20\", \"Venc 06\", \"- 13\")")]
    public void Reads_InstallmentsAndDueDays()
    {
        var month = November();

        var tax = month.Entries.Single(e => e.Description == "Imposto");
        Assert.Equal(20, tax.DueDay);
        Assert.Equal("parcela 4/5", tax.Notes);

        var card = month.Entries.Single(e => e.Group == TargetGroup.Cards && e.Amount == 1200);
        Assert.Equal("Cartão A", card.Description);
        Assert.Equal(6, card.DueDay);
        Assert.Equal(13, month.Entries.Single(e => e.Description == "Loja").DueDay);

        Assert.Equal("parcela 6/10", month.Entries.Single(e => e.Description == "Empréstimo").Notes);
    }

    [Fact(DisplayName = "Valor por fórmula numa linha vira lançamento com o resultado")]
    public void Reads_FormulaValues()
    {
        var entry = November().Entries.Single(e => e.Description == "Total parcial");

        Assert.Equal(1000m, entry.Amount);
        Assert.Contains("fórmula", entry.Notes);
    }

    [Fact(DisplayName = "Dinheiro vira lançamento; a receber e anotações viram notas; legenda é ignorada")]
    public void Reads_Footer()
    {
        var month = November();

        Assert.Contains(month.Entries, e => e is { Group: TargetGroup.Cash, Description: "Pastel", Amount: 35 });
        Assert.Contains(month.Notes, n => n.Contains("Beltrano 2/3") && n.Contains("170"));
        Assert.Contains(month.Notes, n => n.Contains("Passar saldo para o cartão novo") && n.Contains("5.000"));
        Assert.DoesNotContain(month.Notes, n => n.Contains("Valor a receber"));
    }

    [Fact(DisplayName = "Totais da planilha são lidos para a conferência")]
    public void Reads_SheetTotals()
    {
        var month = November();

        Assert.Equal(9800.5m, month.SheetIncome);
        Assert.Equal(month.Entries.Where(e => e.Group is not TargetGroup.Income and not TargetGroup.Cash).Sum(e => e.Amount), month.SheetExpense);
    }
}
