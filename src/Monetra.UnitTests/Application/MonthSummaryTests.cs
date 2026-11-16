using Monetra.Application.Responses;
using Monetra.Domain.Enums;
using Monetra.UnitTests.Domain;

namespace Monetra.UnitTests.Application;

public class MonthSummaryTests
{
    private static readonly Guid User = Guid.NewGuid();

    [Fact(DisplayName = "Resumo soma entradas, despesas pagas, pendentes e atrasadas e calcula o saldo")]
    public void Summary_Totals()
    {
        var month = MonthTests.NewMonth(2026, 11);
        var income = MonthTests.NewGroup(EntryKind.Income, id: 1, name: "Entradas");
        var fixedCosts = MonthTests.NewGroup(EntryKind.Expense, id: 2, name: "Fixos Família");
        var cards = MonthTests.NewGroup(EntryKind.Expense, id: 3, name: "Cartões");

        month.AddEntry(income, "Salário", 8000m, 5, null, User).MarkPaid(new DateOnly(2026, 11, 5), User);
        month.AddEntry(fixedCosts, "Aluguel", 2200m, 10, null, User).MarkPaid(new DateOnly(2026, 11, 10), User);
        month.AddEntry(fixedCosts, "Luz", 220.50m, 15, null, User);          // atrasada em 20/11
        month.AddEntry(cards, "Cartão A", 1000m, 25, null, User);            // pendente em 20/11

        var detail = MonthDetailResponse.From(month, today: new DateOnly(2026, 11, 20));
        var s = detail.Summary;

        Assert.Equal(8000m, s.TotalIncome);
        Assert.Equal(8000m, s.ReceivedIncome);
        Assert.Equal(3420.50m, s.TotalExpense);
        Assert.Equal(2200m, s.PaidExpense);
        Assert.Equal(1000m, s.PendingExpense);
        Assert.Equal(220.50m, s.OverdueExpense);
        Assert.Equal(1, s.OverdueCount);
        Assert.Equal(4579.50m, s.Balance);

        var fixedTotal = Assert.Single(s.Groups, g => g.Name == "Fixos Família");
        Assert.Equal(2420.50m, fixedTotal.Total);
        Assert.Equal(2200m, fixedTotal.Paid);

        Assert.Equal(new DateOnly(2026, 11, 15), Assert.Single(detail.Entries, e => e.Description == "Luz").DueDate);
    }
}
