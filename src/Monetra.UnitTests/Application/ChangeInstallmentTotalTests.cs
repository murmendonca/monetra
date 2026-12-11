using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Installments;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Exceptions;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;

namespace Monetra.UnitTests.Application;

/// <summary>Mudar o total de parcelas de um parcelamento já lançado (avulso ou compra no cartão).</summary>
public class ChangeInstallmentTotalTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private record Seed(AppDbContext Db, int WorkspaceId, int PlanId, int GroupId);

    /// <summary>Novembro a março abertos; parcelamento em 3× a partir de novembro (nov, dez, jan).</summary>
    private static async Task<Seed> SeedAsync(bool onCard = false, bool payDecember = false)
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        InstallmentPlan plan;
        Card? card = null;
        if (onCard)
        {
            var cards = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Cartões");
            card = new Card(cards, "Nubank", null, 10, false);
            db.Cards.Add(card);
            plan = InstallmentPlan.ForCard(card, "Geladeira", 300m, 3, new DateOnly(2026, 11, 1), Owner);
        }
        else
        {
            var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Lançamentos variáveis");
            plan = new InstallmentPlan(group, "Geladeira", 300m, 3, 1, new DateOnly(2026, 11, 1), 10, null, Owner);
        }
        db.InstallmentPlans.Add(plan);

        var months = new[] { (2026, 11), (2026, 12), (2027, 1), (2027, 2), (2027, 3) }
            .Select(m => new Month(workspace.Id, m.Item1, m.Item2)).ToList();
        foreach (var month in months)
        {
            if (card is not null)
                month.ApplyCard(card, Owner);
            month.ApplyInstallment(plan, Owner);
        }
        if (payDecember)
            months[1].Entries.Single(e => e.InstallmentPlan == plan || e.IsCardBill).MarkPaid(new DateOnly(2026, 12, 10), Owner);

        db.Months.AddRange(months);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return new Seed(db, workspace.Id, plan.Id, plan.GroupId);
    }

    private static Mock<ICurrentUserService> User()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(Owner);
        return currentUser;
    }

    private static MonthEntryGenerator Generator(AppDbContext db) =>
        new(new RecurrenceRepository(db), new InstallmentPlanRepository(db), new CardRepository(db), new MonthRepository(db));

    private static UpdateInstallmentPlanCommandHandler Handler(AppDbContext db)
    {
        var currentUser = User();
        return new UpdateInstallmentPlanCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object),
            new CategoryRepository(db), new GroupRepository(db), new InstallmentPlanRepository(db), new EntryRepository(db),
            Generator(db), currentUser.Object, new UnitOfWork(db),
            new FixedClock(new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero)));
    }

    private static UpdateInstallmentPlanCommand Command(Seed s, int total) => new()
    {
        WorkspaceId = s.WorkspaceId, PlanId = s.PlanId, GroupId = s.GroupId,
        Description = "Geladeira", InstallmentAmount = 300m, TotalInstallments = total
    };

    /// <summary>Número da parcela em cada mês aberto (nulo = nada do parcelamento naquele mês).</summary>
    private static async Task<int?[]> NumbersByMonthAsync(AppDbContext db)
    {
        var months = await db.Months.Include(m => m.Entries).ThenInclude(e => e.Purchases).OrderBy(m => m.Reference).ToListAsync();
        return months.Select(m =>
            m.Entries.FirstOrDefault(e => e.InstallmentPlanId != null)?.InstallmentNumber
            ?? m.Entries.SelectMany(e => e.Purchases).FirstOrDefault(p => p.InstallmentPlanId != null)?.InstallmentNumber).ToArray();
    }

    [Fact(DisplayName = "Aumentar o total lança as parcelas que faltam nos meses já abertos")]
    public async Task Increase_AddsMissingInstallments()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db).Handle(Command(s, 5), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value!.TotalInstallments);
        Assert.Equal([1, 2, 3, 4, 5], await NumbersByMonthAsync(s.Db));
    }

    [Fact(DisplayName = "Diminuir o total tira as parcelas em aberto depois da nova última")]
    public async Task Decrease_RemovesInstallmentsAfterNewEnd()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Command(s, 2), CancellationToken.None);

        Assert.Equal([1, 2, null, null, null], await NumbersByMonthAsync(s.Db));
    }

    [Fact(DisplayName = "Não deixa o total ficar abaixo de uma parcela já paga")]
    public async Task Decrease_BelowPaidInstallment_Fails()
    {
        var s = await SeedAsync(payDecember: true);

        var error = await Assert.ThrowsAsync<DomainException>(() => Handler(s.Db).Handle(Command(s, 1), CancellationToken.None));

        Assert.Contains("parcela 2 já foi paga", error.Message);
    }

    [Fact(DisplayName = "Compra parcelada no cartão: aumentar põe as parcelas nas faturas seguintes")]
    public async Task Card_Increase_AddsPurchasesToBills()
    {
        var s = await SeedAsync(onCard: true);

        await Handler(s.Db).Handle(Command(s, 4), CancellationToken.None);

        Assert.Equal([1, 2, 3, 4, null], await NumbersByMonthAsync(s.Db));
    }

    [Fact(DisplayName = "Compra parcelada no cartão: diminuir tira as compras das faturas em aberto")]
    public async Task Card_Decrease_RemovesPurchasesFromBills()
    {
        var s = await SeedAsync(onCard: true);

        await Handler(s.Db).Handle(Command(s, 2), CancellationToken.None);

        Assert.Equal([1, 2, null, null, null], await NumbersByMonthAsync(s.Db));
        var january = await s.Db.Entries.Include(e => e.Purchases).SingleAsync(e => e.Month!.Reference == new DateOnly(2027, 1, 1));
        Assert.Equal(0m, january.Amount);
    }

    [Fact(DisplayName = "Quitar antes uma compra no cartão tira as parcelas das faturas seguintes")]
    public async Task Card_EndEarly_RemovesPurchasesFromBills()
    {
        var s = await SeedAsync(onCard: true);
        var currentUser = User();
        var handler = new EndInstallmentPlanCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(s.Db), currentUser.Object),
            new InstallmentPlanRepository(s.Db), new EntryRepository(s.Db), Generator(s.Db), currentUser.Object, new UnitOfWork(s.Db));

        var result = await handler.Handle(new EndInstallmentPlanCommand { WorkspaceId = s.WorkspaceId, PlanId = s.PlanId, LastYear = 2026, LastMonth = 11 },
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([1, null, null, null, null], await NumbersByMonthAsync(s.Db));
    }

    [Fact(DisplayName = "Aumentar o total de um parcelamento quitado antes volta a lançar as parcelas")]
    public void ChangeTotal_ClearsEarlyEnd()
    {
        var group = new Group(1, "Demais Despesas", Monetra.Domain.Enums.EntryKind.Expense, 1);
        var plan = new InstallmentPlan(group, "Geladeira", 300m, 3, 1, new DateOnly(2026, 11, 1), 10, null, Owner);
        plan.EndAfter(new DateOnly(2026, 11, 1));

        plan.ChangeTotal(4, highestPaidInstallment: 1);

        Assert.Equal(new DateOnly(2027, 2, 1), plan.LastMonth);
    }
}
