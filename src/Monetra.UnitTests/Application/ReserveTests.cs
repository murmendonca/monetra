using Monetra.Application.Responses;
using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;
using Monetra.Domain.Models.Dashboard;
using Monetra.UnitTests.Domain;

namespace Monetra.UnitTests.Application;

public class ReserveTests
{
    private static readonly Guid User = Guid.NewGuid();
    private static readonly DateOnly Oct = new(2026, 10, 1);
    private static readonly DateOnly Nov = new(2026, 11, 1);

    private static EntryFact Fact(DateOnly month, EntryKind kind, decimal amount, bool paid) =>
        new(month, (int)kind, kind.ToString(), (int)kind * 10, kind, kind.ToString(), amount, paid);

    [Fact(DisplayName = "Reserva fica fora das saídas, mas sai do saldo do mês")]
    public void MonthSummary_ReserveIsNotExpense()
    {
        var month = MonthTests.NewMonth();
        month.AddEntry(MonthTests.NewGroup(EntryKind.Income, 1, "Entradas"), "Salário", 5000m, null, null, User);
        month.AddEntry(MonthTests.NewGroup(EntryKind.Expense, 2, "Contas"), "Aluguel", 2000m, null, null, User);
        var saved = month.AddEntry(MonthTests.NewGroup(EntryKind.Reserve, 3, "Reserva"), "Reserva de emergência", 500m, null, null, User);
        month.AddEntry(MonthTests.NewGroup(EntryKind.Reserve, 3, "Reserva"), "Viagem", 300m, null, null, User);
        saved.MarkPaid(new DateOnly(2026, 11, 5), User);

        var summary = MonthDetailResponse.From(month, new DateOnly(2026, 11, 10)).Summary;

        Assert.Equal(2000m, summary.TotalExpense);
        Assert.Equal(800m, summary.TotalReserve);
        Assert.Equal(500m, summary.SavedReserve);
        Assert.Equal(2200m, summary.Balance);   // 5000 - 2000 - 800
    }

    [Fact(DisplayName = "Início: reserva fora dos gastos e acumulada só com o que já foi guardado")]
    public void Dashboard_ReserveAccumulates()
    {
        var facts = new[]
        {
            Fact(Oct, EntryKind.Income, 5000m, true),
            Fact(Oct, EntryKind.Expense, 1000m, true),
            Fact(Oct, EntryKind.Reserve, 400m, true),
            Fact(Nov, EntryKind.Reserve, 400m, true),
            Fact(Nov, EntryKind.Reserve, 250m, false),   // ainda não guardado
        };

        var dashboard = DashboardResponse.Build(Oct, Nov, null, facts, savedBeforePeriod: 1000m);

        Assert.Equal(1000m, dashboard.Totals.Expense);
        Assert.Equal(1050m, dashboard.Totals.Reserve);
        Assert.Equal(3600m, dashboard.Months[0].Balance);   // 5000 - 1000 - 400
        Assert.DoesNotContain(dashboard.Groups, g => g.Name == nameof(EntryKind.Reserve));
        Assert.NotNull(dashboard.Reserve);
        Assert.Equal(1800m, dashboard.Reserve.Total);       // 1000 antes + 400 + 400
        Assert.Equal([1400m, 1800m], dashboard.Reserve.Months.Select(m => m.Accumulated));
    }

    [Fact(DisplayName = "Sem reserva nenhuma, o Início não mostra reserva")]
    public void Dashboard_NoReserve()
    {
        var dashboard = DashboardResponse.Build(Oct, Nov, null, [Fact(Oct, EntryKind.Expense, 10m, true)]);
        Assert.Null(dashboard.Reserve);
    }

    [Fact(DisplayName = "Grupo troca entre despesa e reserva, mas entradas não mudam de tipo")]
    public void Group_ChangeKind()
    {
        var group = MonthTests.NewGroup(EntryKind.Expense);
        group.ChangeKind(EntryKind.Reserve);
        Assert.Equal(EntryKind.Reserve, group.Kind);
        group.ChangeKind(EntryKind.Expense);
        Assert.Equal(EntryKind.Expense, group.Kind);

        Assert.Throws<DomainException>(() => group.ChangeKind(EntryKind.Income));
        Assert.Throws<DomainException>(() => MonthTests.NewGroup(EntryKind.Income).ChangeKind(EntryKind.Reserve));
    }
}
