using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Entries;
using Monetra.Application.Commands.Installments;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Exceptions;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;
using Monetra.UnitTests.Domain;

namespace Monetra.UnitTests.Application;

/// <summary>Parcelamento em que cada parcela tem o seu valor (ex.: IPTU com a primeira maior, financiamento que cai).</summary>
public class VariableInstallmentAmountsTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static InstallmentPlan NewPlan(int total = 3) =>
        new(MonthTests.NewGroup(), "IPTU", 300m, total, 1, new DateOnly(2026, 11, 1), 10, null, Owner);

    [Fact(DisplayName = "Cada mês recebe o valor da sua parcela")]
    public void Generated_EntriesUseEachAmount()
    {
        var plan = NewPlan();
        plan.SetAmounts([500m, 300m, 250m]);

        var amounts = new[] { (2026, 11), (2026, 12), (2027, 1) }.Select(m =>
        {
            var month = new Month(7, m.Item1, m.Item2);
            month.ApplyInstallment(plan, Owner);
            return month.Entries.Single().Amount;
        });

        Assert.Equal([500m, 300m, 250m], amounts);
        Assert.True(plan.HasVariableAmounts);
    }

    [Fact(DisplayName = "A lista precisa ter um valor por parcela; vazia volta a ter um valor só")]
    public void SetAmounts_CountMustMatch()
    {
        var plan = NewPlan();

        Assert.Throws<DomainException>(() => plan.SetAmounts([500m, 300m]));

        plan.SetAmounts([500m, 300m, 250m]);
        plan.SetAmounts([]);
        Assert.False(plan.HasVariableAmounts);
        Assert.Equal(300m, plan.AmountFor(1));
    }

    [Fact(DisplayName = "Mudar o total: as parcelas novas repetem o valor da última; as que saem levam o valor junto")]
    public void ChangeTotal_ResizesAmounts()
    {
        var plan = NewPlan();
        plan.SetAmounts([500m, 300m, 250m]);

        plan.ChangeTotal(5, highestPaidInstallment: 0);
        Assert.Equal([500m, 300m, 250m, 250m, 250m], plan.InstallmentAmounts!);

        plan.ChangeTotal(2, highestPaidInstallment: 0);
        Assert.Equal([500m, 300m], plan.InstallmentAmounts!);
    }

    [Fact(DisplayName = "O que falta pagar soma o valor de cada parcela restante")]
    public void Response_RemainingSumsEachAmount()
    {
        var plan = NewPlan();
        plan.SetAmounts([500m, 300m, 250m]);

        var response = InstallmentPlanResponse.From(plan, paidInApp: 1, currentMonth: new DateOnly(2026, 12, 1));

        Assert.Equal(550m, response.RemainingAmount);
        Assert.Equal([500m, 300m, 250m], response.InstallmentAmounts!);
    }

    private record Seed(AppDbContext Db, int WorkspaceId, int PlanId, int GroupId);

    /// <summary>Novembro a janeiro abertos; IPTU em 3× de valores diferentes a partir de novembro.</summary>
    private static async Task<Seed> SeedAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Lançamentos variáveis");
        var plan = new InstallmentPlan(group, "IPTU", 300m, 3, 1, new DateOnly(2026, 11, 1), 10, null, Owner);
        plan.SetAmounts([500m, 300m, 250m]);
        db.InstallmentPlans.Add(plan);

        var months = new[] { (2026, 11), (2026, 12), (2027, 1) }.Select(m => new Month(workspace.Id, m.Item1, m.Item2)).ToList();
        foreach (var month in months)
            month.ApplyInstallment(plan, Owner);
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

    private static FixedClock Clock() => new(new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero));

    private static UpdateInstallmentPlanCommandHandler PlanHandler(AppDbContext db)
    {
        var currentUser = User();
        return new UpdateInstallmentPlanCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object),
            new CategoryRepository(db), new GroupRepository(db), new InstallmentPlanRepository(db), new EntryRepository(db),
            Generator(db), currentUser.Object, new UnitOfWork(db), Clock());
    }

    private static UpdateEntryCommandHandler EntryHandler(AppDbContext db)
    {
        var currentUser = User();
        return new UpdateEntryCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object),
            new CategoryRepository(db), new EntryRepository(db), new GroupRepository(db),
            new InstallmentPlanRepository(db), new MonthRepository(db), new RecurrenceRepository(db),
            Generator(db), currentUser.Object, new UnitOfWork(db), Clock());
    }

    private static async Task<decimal[]> AmountsByMonthAsync(AppDbContext db) =>
        (await db.Months.Include(m => m.Entries).OrderBy(m => m.Reference).ToListAsync())
        .Select(m => m.Entries.Single().Amount).ToArray();

    [Fact(DisplayName = "Editar a lista de valores atualiza as parcelas pendentes dos meses abertos")]
    public async Task UpdatePlan_WithAmounts_UpdatesPending()
    {
        var s = await SeedAsync();

        var result = await PlanHandler(s.Db).Handle(new UpdateInstallmentPlanCommand
        {
            WorkspaceId = s.WorkspaceId, PlanId = s.PlanId, GroupId = s.GroupId, Description = "IPTU",
            InstallmentAmount = 500m, InstallmentAmounts = [500m, 320m, 280m], ApplyToPendingEntries = true,
            FromYear = 2026, FromMonth = 11
        }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([500m, 320m, 280m], await AmountsByMonthAsync(s.Db));
    }

    [Fact(DisplayName = "\"Este e os próximos\" sem lista dá o novo valor à parcela do mês e às seguintes")]
    public async Task UpdatePlan_FromMonth_FillsFollowing()
    {
        var s = await SeedAsync();

        await PlanHandler(s.Db).Handle(new UpdateInstallmentPlanCommand
        {
            WorkspaceId = s.WorkspaceId, PlanId = s.PlanId, GroupId = s.GroupId, Description = "IPTU",
            InstallmentAmount = 350m, ApplyToPendingEntries = true, FromYear = 2026, FromMonth = 12
        }, CancellationToken.None);

        Assert.Equal([500m, 350m, 350m], await AmountsByMonthAsync(s.Db));
        Assert.Equal([500m, 350m, 350m], (await s.Db.InstallmentPlans.SingleAsync()).InstallmentAmounts!);
    }

    [Fact(DisplayName = "Mudar o valor de uma parcela no mês fica guardado no parcelamento")]
    public async Task UpdateEntry_StoresAmountInPlan()
    {
        var s = await SeedAsync();
        var december = await s.Db.Entries.SingleAsync(e => e.InstallmentNumber == 2);
        s.Db.ChangeTracker.Clear();

        var result = await EntryHandler(s.Db).Handle(new UpdateEntryCommand
        {
            WorkspaceId = s.WorkspaceId, EntryId = december.Id, GroupId = s.GroupId, Description = "IPTU", Amount = 310m, DueDay = 10
        }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([500m, 310m, 250m], (await s.Db.InstallmentPlans.SingleAsync()).InstallmentAmounts!);
        Assert.Equal([500m, 310m, 250m], await AmountsByMonthAsync(s.Db));
    }

    [Fact(DisplayName = "Avulso que vira parcelamento pode ter valores diferentes por parcela")]
    public async Task ConvertEntry_WithAmounts()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();
        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Lançamentos variáveis");
        var months = new[] { (2026, 11), (2026, 12), (2027, 1) }.Select(m => new Month(workspace.Id, m.Item1, m.Item2)).ToList();
        var entry = months[0].AddEntry(group, "Financiamento", 400m, 10, null, Owner);
        db.Months.AddRange(months);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        // Este é a parcela 2 de 4: a 1 já passou; 2, 3 e 4 caem em novembro, dezembro e janeiro.
        var result = await EntryHandler(db).Handle(new UpdateEntryCommand
        {
            WorkspaceId = workspace.Id, EntryId = entry.Id, GroupId = group.Id, Description = "Financiamento", Amount = 400m, DueDay = 10,
            CurrentInstallment = 2, TotalInstallments = 4, InstallmentAmounts = [400m, 380m, 360m, 340m]
        }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([400m, 380m, 360m, 340m], (await db.InstallmentPlans.SingleAsync()).InstallmentAmounts!);
        Assert.Equal([380m, 360m, 340m], await AmountsByMonthAsync(db));
    }
}
