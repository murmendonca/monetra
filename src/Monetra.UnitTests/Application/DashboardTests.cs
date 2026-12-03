using Monetra.Application.Responses;
using Monetra.Domain.Enums;
using Monetra.Domain.Models.Dashboard;

namespace Monetra.UnitTests.Application;

public class DashboardTests
{
    private static readonly DateOnly Oct = new(2026, 10, 1);
    private static readonly DateOnly Nov = new(2026, 11, 1);
    private static readonly DateOnly Dec = new(2026, 12, 1);

    private static EntryFact Income(DateOnly month, decimal amount) =>
        new(month, 1, "Entradas", 10, EntryKind.Income, "Salário", amount, true);

    private static EntryFact Expense(DateOnly month, string group, string description, decimal amount, bool paid = false) =>
        new(month, group == "Fixos" ? 2 : 3, group, group == "Fixos" ? 20 : 30, EntryKind.Expense, description, amount, paid);

    [Fact(DisplayName = "Série mensal cobre todo o período, inclusive meses sem lançamentos")]
    public void Months_CoverWholePeriod()
    {
        var facts = new[] { Income(Oct, 5000m), Expense(Oct, "Fixos", "Aluguel", 2000m, paid: true), Income(Dec, 5000m) };

        var dashboard = DashboardResponse.Build(Oct, Dec, (Oct, Dec), facts);

        Assert.Equal(3, dashboard.Months.Count);
        Assert.False(dashboard.Months[1].HasData);
        Assert.Equal(3000m, dashboard.Months[0].Balance);
        Assert.Equal(2000m, dashboard.Months[0].PaidExpense);
        Assert.Equal(2, dashboard.Totals.MonthsWithData);
        Assert.Equal(5000m, dashboard.Totals.AverageIncome);
        Assert.Equal(1000m, dashboard.Totals.AverageExpense);
        Assert.Equal(8000m, dashboard.Totals.Balance);
    }

    [Fact(DisplayName = "Gasto por grupo vem do maior para o menor, com participação e média mensal")]
    public void Groups_SortedWithShare()
    {
        var facts = new[]
        {
            Expense(Oct, "Fixos", "Aluguel", 3000m),
            Expense(Nov, "Fixos", "Aluguel", 3000m),
            Expense(Nov, "Cartões", "Nubank", 2000m),
        };

        var dashboard = DashboardResponse.Build(Oct, Nov, null, facts);

        Assert.Collection(dashboard.Groups,
            g => { Assert.Equal("Fixos", g.Name); Assert.Equal(0.75m, g.Share); Assert.Equal(3000m, g.MonthlyAverage); },
            g => { Assert.Equal("Cartões", g.Name); Assert.Equal(0.25m, g.Share); });
        Assert.Null(dashboard.FirstYear);
    }

    [Fact(DisplayName = "Maiores gastos juntam a mesma descrição dos vários meses")]
    public void TopExpenses_MergeSameDescription()
    {
        var facts = new[]
        {
            Expense(Oct, "Fixos", "Escola", 1000m),
            Expense(Nov, "Fixos", " escola ", 1000m),
            Expense(Nov, "Cartões", "Nubank", 1500m),
        };

        var top = DashboardResponse.Build(Oct, Nov, null, facts).TopExpenses;

        Assert.Equal("Escola", top[0].Description);
        Assert.Equal(2000m, top[0].Total);
        Assert.Equal(2, top[0].Months);
        Assert.Equal("Nubank", top[1].Description);
    }

    [Fact(DisplayName = "Gasto por categoria soma os pedaços, do maior para o menor, com \"Sem categoria\" por último")]
    public void Categories_SumAndOrder()
    {
        var categoryFacts = new List<CategoryFact>
        {
            new(null, null, 900m),
            new(1, "Mercado", 300m),
            new(2, "Saúde", 500m),
            new(1, "Mercado", 300m),
        };

        var categories = DashboardResponse.Build(Oct, Nov, null, [], categoryFacts).Categories;

        Assert.Equal(["Mercado", "Saúde", "Sem categoria"], categories.Select(c => c.Name));
        Assert.Equal(600m, categories[0].Total);
        Assert.Equal(0.3m, categories[0].Share);
        Assert.Null(categories[2].CategoryId);
    }
}
