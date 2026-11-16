using System.Reflection;
using Monetra.Application.Responses;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.UnitTests.Domain;

public class RecurrenceAndInstallmentTests
{
    private static readonly Guid User = Guid.NewGuid();
    private static DateOnly M(int year, int month) => new(year, month, 1);

    private static T WithId<T>(T entity, int id)
    {
        typeof(T).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)!.SetValue(entity, id);
        return entity;
    }

    private static InstallmentPlan Plan(int total = 10, int first = 1, DateOnly? firstMonth = null, decimal amount = 100m) =>
        WithId(new InstallmentPlan(MonthTests.NewGroup(), "Geladeira", amount, total, first, firstMonth ?? M(2026, 11), 10, null, User), 5);

    [Fact(DisplayName = "Recorrência vale do mês inicial em diante até o encerramento")]
    public void Recurrence_AppliesTo()
    {
        var recurrence = new Recurrence(MonthTests.NewGroup(), "Aluguel", 2200m, 10, null, new DateOnly(2026, 11, 20), User);

        Assert.Equal(M(2026, 11), recurrence.StartMonth);
        Assert.False(recurrence.AppliesTo(M(2026, 10)));
        Assert.True(recurrence.AppliesTo(M(2027, 5)));

        recurrence.EndAfter(M(2027, 2));
        Assert.True(recurrence.AppliesTo(M(2027, 2)));
        Assert.False(recurrence.AppliesTo(M(2027, 3)));
    }

    [Fact(DisplayName = "Parcelamento calcula o número da parcela de cada mês")]
    public void Installment_NumberPerMonth()
    {
        var plan = Plan(total: 10, first: 1, firstMonth: M(2026, 11));

        Assert.Null(plan.InstallmentNumberFor(M(2026, 10)));
        Assert.Equal(1, plan.InstallmentNumberFor(M(2026, 11)));
        Assert.Equal(3, plan.InstallmentNumberFor(M(2027, 1)));
        Assert.Equal(10, plan.InstallmentNumberFor(M(2027, 8)));
        Assert.Null(plan.InstallmentNumberFor(M(2027, 9)));
        Assert.Equal(M(2027, 8), plan.LastMonth);
    }

    [Fact(DisplayName = "Parcelamento já em andamento começa na parcela informada")]
    public void Installment_StartingMidway()
    {
        var plan = Plan(total: 10, first: 7, firstMonth: M(2026, 11));

        Assert.Equal(7, plan.InstallmentNumberFor(M(2026, 11)));
        Assert.Equal(M(2027, 2), plan.LastMonth);
        Assert.Equal(10, plan.InstallmentNumberFor(M(2027, 2)));
    }

    [Fact(DisplayName = "Encerrar parcelamento antecipa o último mês")]
    public void Installment_EndEarly()
    {
        var plan = Plan(total: 10, firstMonth: M(2026, 11));

        plan.EndAfter(M(2026, 12));

        Assert.Equal(M(2026, 12), plan.LastMonth);
        Assert.Null(plan.InstallmentNumberFor(M(2027, 1)));
    }

    [Theory(DisplayName = "Parcelas e parcela inicial inválidas são rejeitadas")]
    [InlineData(0, 1)]
    [InlineData(10, 0)]
    [InlineData(10, 11)]
    public void Installment_Invalid(int total, int first) =>
        Assert.Throws<DomainException>(() =>
            new InstallmentPlan(MonthTests.NewGroup(), "X", 10m, total, first, M(2026, 11), null, null, User));

    [Fact(DisplayName = "Abrir mês lança recorrência e parcela uma única vez")]
    public void Month_AppliesTemplatesOnce()
    {
        var month = MonthTests.NewMonth(2027, 1);
        var recurrence = WithId(new Recurrence(MonthTests.NewGroup(), "Escola", 800m, 10, null, M(2026, 11), User), 3);
        var plan = Plan(total: 10, firstMonth: M(2026, 11));

        Assert.True(month.ApplyRecurrence(recurrence, User));
        Assert.False(month.ApplyRecurrence(recurrence, User));
        Assert.True(month.ApplyInstallment(plan, User));
        Assert.False(month.ApplyInstallment(plan, User));

        var installment = Assert.Single(month.Entries, e => e.InstallmentPlanId == plan.Id);
        Assert.Equal(3, installment.InstallmentNumber);
        Assert.Equal(100m, installment.Amount);
        Assert.Single(month.Entries, e => e.RecurrenceId == recurrence.Id);
    }

    [Fact(DisplayName = "Mês fora do período ou fechado não recebe lançamentos gerados")]
    public void Month_SkipsOutOfRangeOrClosed()
    {
        var plan = Plan(total: 2, firstMonth: M(2026, 11));
        Assert.False(MonthTests.NewMonth(2027, 1).ApplyInstallment(plan, User));

        var closed = MonthTests.NewMonth(2026, 11);
        closed.Close(DateTime.UtcNow);
        Assert.False(closed.ApplyInstallment(plan, User));
    }

    [Fact(DisplayName = "Copiar do mês anterior ignora recorrências e parcelas")]
    public void Copy_SkipsGeneratedEntries()
    {
        var november = MonthTests.NewMonth(2026, 11);
        november.AddEntry(MonthTests.NewGroup(), "Avulso", 50m, null, null, User);
        november.ApplyRecurrence(WithId(new Recurrence(MonthTests.NewGroup(), "Aluguel", 2200m, 10, null, M(2026, 11), User), 1), User);
        november.ApplyInstallment(Plan(), User);

        var december = MonthTests.NewMonth(2026, 12);
        december.CopyEntriesFrom(november, User);

        Assert.Equal("Avulso", Assert.Single(december.Entries).Description);
    }

    [Fact(DisplayName = "Progresso conta parcelas anteriores ao cadastro como pagas")]
    public void Progress_CountsPreviousInstallments()
    {
        var plan = Plan(total: 10, first: 3, firstMonth: M(2026, 11), amount: 150m);

        var response = InstallmentPlanResponse.From(plan, paidInApp: 2, currentMonth: M(2027, 1));

        Assert.Equal(4, response.PaidInstallments);          // 2 antes do cadastro + 2 pagas no app
        Assert.Equal(6, response.RemainingInstallments);
        Assert.Equal(900m, response.RemainingAmount);
        Assert.False(response.Finished);
        Assert.Equal((2027, 6), (response.LastYear, response.LastMonth));
    }
}
