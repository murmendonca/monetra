using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Entries;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;

namespace Monetra.UnitTests.Application;

/// <summary>Excluir "este e os próximos": avulso que se repete, fixo e parcelamento.</summary>
public class DeleteEntryFollowingTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private record Seed(AppDbContext Db, int WorkspaceId, Group Group, Month[] Months);

    /// <summary>Outubro a janeiro abertos e fevereiro fechado, todos vazios.</summary>
    private static async Task<Seed> SeedAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Lançamentos variáveis");
        Month[] months = [new(workspace.Id, 2026, 10), new(workspace.Id, 2026, 11), new(workspace.Id, 2026, 12), new(workspace.Id, 2027, 1), new(workspace.Id, 2027, 2)];
        db.Months.AddRange(months);
        await db.SaveChangesAsync();
        return new Seed(db, workspace.Id, group, months);
    }

    private static async Task CloseFebruaryAsync(Seed s)
    {
        s.Months[4].Close(DateTime.UtcNow);
        await s.Db.SaveChangesAsync();
        s.Db.ChangeTracker.Clear();
    }

    private static DeleteEntryCommandHandler Handler(AppDbContext db)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(Owner);
        var months = new MonthRepository(db);
        return new DeleteEntryCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object),
            new EntryRepository(db), new RecurrenceRepository(db), months,
            new MonthEntryGenerator(new RecurrenceRepository(db), new InstallmentPlanRepository(db), new CardRepository(db), months),
            new UnitOfWork(db));
    }

    private static Task<bool> Delete(Seed s, int entryId, bool following) =>
        Handler(s.Db).Handle(new DeleteEntryCommand { WorkspaceId = s.WorkspaceId, EntryId = entryId, IncludeFollowing = following }, CancellationToken.None)
            .ContinueWith(t => t.Result.IsSuccess);

    private static Task<List<string>> DescriptionsAsync(AppDbContext db, int year, int month) =>
        db.Entries.Where(e => e.Month!.Reference == new DateOnly(year, month, 1)).Select(e => e.Description).ToListAsync();

    [Fact(DisplayName = "Avulso: apaga este e as cópias em aberto dos meses seguintes")]
    public async Task Standalone_DeletesFollowingCopies()
    {
        var s = await SeedAsync();
        s.Months[0].AddEntry(s.Group, "Escola", 800m, 10, null, Owner);
        var entry = s.Months[1].AddEntry(s.Group, "Escola", 800m, 10, null, Owner);
        s.Months[2].AddEntry(s.Group, "escola", 800m, 10, null, Owner);
        s.Months[2].AddEntry(s.Group, "Escola", 800m, 10, null, Owner).MarkPaid(new DateOnly(2026, 12, 1), Owner);
        s.Months[3].AddEntry(s.Group, "Escola", 800m, 10, null, Owner);
        s.Months[4].AddEntry(s.Group, "Escola", 800m, 10, null, Owner);
        await s.Db.SaveChangesAsync();
        await CloseFebruaryAsync(s);

        Assert.True(await Delete(s, entry.Id, following: true));

        Assert.Single(await DescriptionsAsync(s.Db, 2026, 10));
        Assert.Empty(await DescriptionsAsync(s.Db, 2026, 11));
        Assert.Single(await DescriptionsAsync(s.Db, 2026, 12)); // a já paga fica
        Assert.Empty(await DescriptionsAsync(s.Db, 2027, 1));
        Assert.Single(await DescriptionsAsync(s.Db, 2027, 2)); // mês fechado não muda
    }

    [Fact(DisplayName = "Sem a opção, só o lançamento deste mês sai")]
    public async Task WithoutOption_OnlyThis()
    {
        var s = await SeedAsync();
        var entry = s.Months[1].AddEntry(s.Group, "Escola", 800m, 10, null, Owner);
        s.Months[2].AddEntry(s.Group, "Escola", 800m, 10, null, Owner);
        await s.Db.SaveChangesAsync();
        s.Db.ChangeTracker.Clear();

        Assert.True(await Delete(s, entry.Id, following: false));

        Assert.Empty(await DescriptionsAsync(s.Db, 2026, 11));
        Assert.Single(await DescriptionsAsync(s.Db, 2026, 12));
    }

    [Fact(DisplayName = "Fixo: encerra no mês anterior e apaga os pendentes seguintes")]
    public async Task Recurrence_EndsBeforeThisMonth()
    {
        var s = await SeedAsync();
        var recurrence = new Recurrence(s.Group, "Internet", 100m, 10, null, new DateOnly(2026, 10, 1), Owner);
        s.Db.Recurrences.Add(recurrence);
        foreach (var month in s.Months[..4])
            month.ApplyRecurrence(recurrence, Owner);
        await s.Db.SaveChangesAsync();
        var november = await s.Db.Entries.SingleAsync(e => e.Month!.Reference == new DateOnly(2026, 11, 1));
        s.Db.ChangeTracker.Clear();

        Assert.True(await Delete(s, november.Id, following: true));

        Assert.Single(await DescriptionsAsync(s.Db, 2026, 10));
        Assert.Empty(await DescriptionsAsync(s.Db, 2026, 11));
        Assert.Empty(await DescriptionsAsync(s.Db, 2026, 12));
        Assert.Empty(await DescriptionsAsync(s.Db, 2027, 1));
        Assert.Equal(new DateOnly(2026, 10, 1), (await s.Db.Recurrences.SingleAsync()).EndMonth);
    }

    [Fact(DisplayName = "Parcelamento: encerra no mês anterior e apaga as parcelas pendentes seguintes")]
    public async Task Plan_EndsBeforeThisMonth()
    {
        var s = await SeedAsync();
        var plan = new InstallmentPlan(s.Group, "Geladeira", 300m, 10, 1, new DateOnly(2026, 10, 1), 10, null, Owner);
        s.Db.InstallmentPlans.Add(plan);
        foreach (var month in s.Months[..4])
            month.ApplyInstallment(plan, Owner);
        await s.Db.SaveChangesAsync();
        var december = await s.Db.Entries.SingleAsync(e => e.Month!.Reference == new DateOnly(2026, 12, 1));
        s.Db.ChangeTracker.Clear();

        Assert.True(await Delete(s, december.Id, following: true));

        Assert.Single(await DescriptionsAsync(s.Db, 2026, 10));
        Assert.Single(await DescriptionsAsync(s.Db, 2026, 11));
        Assert.Empty(await DescriptionsAsync(s.Db, 2026, 12));
        Assert.Empty(await DescriptionsAsync(s.Db, 2027, 1));
        Assert.Equal(new DateOnly(2026, 11, 1), (await s.Db.InstallmentPlans.SingleAsync()).EndedAfterMonth);
    }
}
