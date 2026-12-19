using Monetra.Domain.Enums;
using Monetra.Domain.Models.Dashboard;

namespace Monetra.Application.Responses;

public record DashboardMonthResponse(int Year, int Month, bool HasData, decimal Income, decimal Expense, decimal Balance, decimal PaidExpense, decimal Reserve);

public record DashboardGroupResponse(int GroupId, string Name, decimal Total, decimal Share, decimal MonthlyAverage);

/// <summary>Gasto por categoria; CategoryId nulo agrupa o que ficou sem categoria.</summary>
public record DashboardCategoryResponse(int? CategoryId, string Name, decimal Total, decimal Share);

public record DashboardTopExpenseResponse(string Description, string GroupName, decimal Total, int Months);

public record DashboardTotalsResponse(
    decimal Income,
    decimal Expense,
    decimal Balance,
    decimal AverageIncome,
    decimal AverageExpense,
    int MonthsWithData,
    decimal Reserve);

/// <summary>A reserva acumulada: tudo o que já foi guardado (marcado como guardado) até o fim do período, mês a mês.</summary>
public record DashboardReserveResponse(decimal Total, IReadOnlyList<DashboardReservePointResponse> Months);

public record DashboardReservePointResponse(int Year, int Month, decimal Saved, decimal Accumulated);

/// <summary>Visão consolidada de um período: totais, evolução mês a mês, gasto por grupo e maiores gastos.</summary>
public record DashboardResponse(
    int FromYear,
    int FromMonth,
    int ToYear,
    int ToMonth,
    int? FirstYear,
    int? FirstMonth,
    int? LastYear,
    int? LastMonth,
    DashboardTotalsResponse Totals,
    IReadOnlyList<DashboardMonthResponse> Months,
    IReadOnlyList<DashboardGroupResponse> Groups,
    IReadOnlyList<DashboardTopExpenseResponse> TopExpenses,
    IReadOnlyList<DashboardCategoryResponse> Categories,
    DashboardReserveResponse? Reserve)
{
    public const string UncategorizedName = "Sem categoria";

    public const int TopExpensesCount = 8;

    public static DashboardResponse Build(DateOnly from, DateOnly to, (DateOnly First, DateOnly Last)? available, IReadOnlyList<EntryFact> facts,
        IReadOnlyList<CategoryFact>? categoryFacts = null, decimal savedBeforePeriod = 0)
    {
        var months = new List<DashboardMonthResponse>();
        for (var reference = from; reference <= to; reference = reference.AddMonths(1))
        {
            var ofMonth = facts.Where(f => f.Reference == reference).ToList();
            var income = ofMonth.Where(f => f.Kind == EntryKind.Income).Sum(f => f.Amount);
            var expense = ofMonth.Where(f => f.Kind == EntryKind.Expense).Sum(f => f.Amount);
            var paid = ofMonth.Where(f => f.Kind == EntryKind.Expense && f.Paid).Sum(f => f.Amount);
            var reserved = ofMonth.Where(f => f.Kind == EntryKind.Reserve).Sum(f => f.Amount);
            months.Add(new DashboardMonthResponse(reference.Year, reference.Month, ofMonth.Count > 0, income, expense, income - expense - reserved, paid, reserved));
        }

        var withData = months.Count(m => m.HasData);
        var totalIncome = months.Sum(m => m.Income);
        var totalExpense = months.Sum(m => m.Expense);
        var totalReserve = months.Sum(m => m.Reserve);

        // Reserva acumulada: só conta o que já foi marcado como guardado.
        DashboardReserveResponse? reserve = null;
        if (savedBeforePeriod != 0 || facts.Any(f => f.Kind == EntryKind.Reserve))
        {
            var accumulated = savedBeforePeriod;
            var points = new List<DashboardReservePointResponse>();
            foreach (var m in months)
            {
                var reference = new DateOnly(m.Year, m.Month, 1);
                var saved = facts.Where(f => f.Kind == EntryKind.Reserve && f.Paid && f.Reference == reference).Sum(f => f.Amount);
                accumulated += saved;
                points.Add(new DashboardReservePointResponse(m.Year, m.Month, saved, accumulated));
            }

            reserve = new DashboardReserveResponse(accumulated, points);
        }
        var expenses = facts.Where(f => f.Kind == EntryKind.Expense).ToList();

        var groups = expenses
            .GroupBy(f => new { f.GroupId, f.GroupName, f.GroupSortOrder })
            .Select(g => new DashboardGroupResponse(
                g.Key.GroupId,
                g.Key.GroupName,
                g.Sum(f => f.Amount),
                totalExpense == 0 ? 0 : Math.Round(g.Sum(f => f.Amount) / totalExpense, 4),
                withData == 0 ? 0 : Math.Round(g.Sum(f => f.Amount) / withData, 2)))
            .Where(g => g.Total > 0)
            .OrderByDescending(g => g.Total)
            .ToList();

        // Descrições iguais (sem diferenciar maiúsculas/espaços) somam juntas: "Escola" em todo mês vira um item só.
        var topExpenses = expenses
            .GroupBy(f => f.Description.Trim().ToUpperInvariant())
            .Select(g => new DashboardTopExpenseResponse(
                g.First().Description.Trim(),
                g.GroupBy(f => f.GroupName).OrderByDescending(x => x.Sum(f => f.Amount)).First().Key,
                g.Sum(f => f.Amount),
                g.Select(f => f.Reference).Distinct().Count()))
            .Where(t => t.Total > 0)
            .OrderByDescending(t => t.Total)
            .Take(TopExpensesCount)
            .ToList();

        var categorized = categoryFacts ?? [];
        var categoryTotal = categorized.Sum(f => f.Amount);
        var categories = categorized
            .GroupBy(f => f.CategoryId)
            .Select(g => new DashboardCategoryResponse(
                g.Key,
                g.Key is null ? UncategorizedName : g.First().CategoryName ?? UncategorizedName,
                g.Sum(f => f.Amount),
                categoryTotal == 0 ? 0 : Math.Round(g.Sum(f => f.Amount) / categoryTotal, 4)))
            .Where(c => c.Total > 0)
            // "Sem categoria" vai sempre por último, para não esconder as categorias de verdade.
            .OrderBy(c => c.CategoryId is null)
            .ThenByDescending(c => c.Total)
            .ToList();

        var totals = new DashboardTotalsResponse(
            totalIncome,
            totalExpense,
            totalIncome - totalExpense - totalReserve,
            withData == 0 ? 0 : Math.Round(totalIncome / withData, 2),
            withData == 0 ? 0 : Math.Round(totalExpense / withData, 2),
            withData,
            totalReserve);

        return new DashboardResponse(
            from.Year, from.Month, to.Year, to.Month,
            available?.First.Year, available?.First.Month, available?.Last.Year, available?.Last.Month,
            totals, months, groups, topExpenses, categories, reserve);
    }
}
