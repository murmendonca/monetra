using Monetra.Application.Responses;
using Monetra.Domain.Enums;
using Monetra.Domain.Models.Dashboard;

namespace Monetra.UnitTests.Application;

public class InstallmentOutlookTests
{
    private static readonly DateOnly Nov = new(2026, 11, 1);

    private static InstallmentPlanResponse Plan(decimal amount, int remaining, int lastYear, int lastMonth, EntryKind kind = EntryKind.Expense,
        decimal[]? amounts = null) =>
        new(1, 2, "Demais Despesas", kind, "Geladeira", amount, amounts, 10, 1, 2026, 1, lastYear, lastMonth, 10, null,
            PaidInstallments: 10 - remaining, RemainingInstallments: remaining, RemainingAmount: remaining * amount,
            EndedEarly: false, Finished: false, CardId: null, CardName: null, CategoryId: null, Audit: new(null, default, null, default));

    private static InstallmentNoteFact Note(DateOnly month, string description, decimal amount, string notes, bool paid = false) =>
        new(month, description, "Fixos Família", amount, paid, notes);

    [Fact(DisplayName = "Parcelamento cadastrado: as parcelas que faltam são as últimas até o fim")]
    public void Plan_RemainingAreTheLastMonths()
    {
        var outlook = InstallmentOutlookResponse.Build(Nov, [Plan(300m, 3, 2027, 1)], []);

        Assert.Equal(900m, outlook.TotalRemaining);
        Assert.Equal((2027, 1), (outlook.EndYear, outlook.EndMonth));
        Assert.Equal([(2026, 11), (2026, 12), (2027, 1)], outlook.Months.Select(m => (m.Year, m.Month)));
        Assert.Equal(300m, outlook.CurrentMonthAmount);
    }

    [Fact(DisplayName = "Parcelas com valores diferentes: cada mês soma o valor da sua parcela")]
    public void Plan_VariableAmounts()
    {
        // 10 parcelas, faltam as 3 últimas (8, 9 e 10), de nov a jan.
        var amounts = new[] { 100m, 100m, 100m, 100m, 100m, 100m, 100m, 200m, 300m, 400m };
        var outlook = InstallmentOutlookResponse.Build(Nov, [Plan(100m, 3, 2027, 1, amounts: amounts)], []);

        Assert.Equal(900m, outlook.TotalRemaining);
        Assert.Equal([200m, 300m, 400m], outlook.Months.Select(m => m.Amount));
        Assert.True(outlook.Items.Single().VariableAmounts);
    }

    [Fact(DisplayName = "Parcelamento de entrada ou já quitado não entra na conta")]
    public void Plan_IgnoresIncomeAndFinished()
    {
        var outlook = InstallmentOutlookResponse.Build(Nov, [Plan(300m, 3, 2027, 1, EntryKind.Income), Plan(300m, 0, 2026, 10)], []);

        Assert.Empty(outlook.Items);
        Assert.Equal(0m, outlook.TotalRemaining);
        Assert.Null(outlook.EndYear);
    }

    [Fact(DisplayName = "Planilha: vale a última anotação; conta o que está em aberto daqui em diante e projeta o resto")]
    public void Notes_ProjectFromLatest()
    {
        var facts = new[]
        {
            Note(new DateOnly(2026, 10, 1), "Entrada carro", 2800m, "parcela 3/10", paid: true),
            Note(Nov, "Entrada carro", 2800m, "parcela 7/13"),
            Note(new DateOnly(2026, 12, 1), "entrada carro ", 2800m, "parcela 8/13"),
        };

        var item = Assert.Single(InstallmentOutlookResponse.Build(Nov, [], facts).Items);

        // Nov e Dez em aberto + 5 depois de dezembro (8/13) = 7 parcelas, até maio/2027.
        Assert.Equal(7, item.RemainingInstallments);
        Assert.Equal(7 * 2800m, item.RemainingAmount);
        Assert.Equal((2027, 5), (item.LastYear, item.LastMonth));
        Assert.True(item.FromNotes);
    }

    [Fact(DisplayName = "Planilha: parcelas já terminadas ou pagas não aparecem")]
    public void Notes_IgnoreFinished()
    {
        var facts = new[]
        {
            Note(new DateOnly(2026, 5, 1), "Celular", 200m, "parcela 10/10", paid: true),
            Note(Nov, "Curso", 500m, "parcela 4/4", paid: true),
        };

        Assert.Empty(InstallmentOutlookResponse.Build(Nov, [], facts).Items);
    }
}
