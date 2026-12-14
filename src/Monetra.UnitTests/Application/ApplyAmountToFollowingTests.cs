using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Entries;
using Monetra.Application.Queries.Entries;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;

namespace Monetra.UnitTests.Application;

/// <summary>Mudar o valor de um lançamento avulso e levar o novo valor às cópias dos meses seguintes.</summary>
public class ApplyAmountToFollowingTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private record Seed(AppDbContext Db, int WorkspaceId, int GroupId, int EntryId);

    /// <summary>
    /// "Internet" avulsa de R$ 100 em outubro, novembro (a editada), dezembro e janeiro. Em dezembro também há uma
    /// já paga e outra em outro grupo; fevereiro está fechado.
    /// </summary>
    private static async Task<Seed> SeedAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Lançamentos variáveis");
        var other = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Alimentação");

        var october = new Month(workspace.Id, 2026, 10);
        october.AddEntry(group, "Internet", 100m, 10, null, Owner);
        var november = new Month(workspace.Id, 2026, 11);
        var entry = november.AddEntry(group, "Internet", 100m, 10, null, Owner);
        var december = new Month(workspace.Id, 2026, 12);
        december.AddEntry(group, "internet ", 100m, 10, "plano novo", Owner);
        december.AddEntry(group, "Internet", 100m, 10, null, Owner).MarkPaid(new DateOnly(2026, 12, 1), Owner);
        december.AddEntry(other, "Internet", 100m, 10, null, Owner);
        var january = new Month(workspace.Id, 2027, 1);
        january.AddEntry(group, "Internet", 100m, 10, null, Owner);
        var february = new Month(workspace.Id, 2027, 2);
        february.AddEntry(group, "Internet", 100m, 10, null, Owner);
        february.Close(DateTime.UtcNow);

        db.Months.AddRange(october, november, december, january, february);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return new Seed(db, workspace.Id, group.Id, entry.Id);
    }

    private static Mock<ICurrentUserService> CurrentUser()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(Owner);
        return currentUser;
    }

    private static UpdateEntryCommandHandler Handler(AppDbContext db)
    {
        var currentUser = CurrentUser();
        return new UpdateEntryCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object),
            new CategoryRepository(db), new EntryRepository(db), new GroupRepository(db),
            new InstallmentPlanRepository(db), new MonthRepository(db), new RecurrenceRepository(db),
            new MonthEntryGenerator(new RecurrenceRepository(db), new InstallmentPlanRepository(db), new CardRepository(db), new MonthRepository(db)),
            currentUser.Object, new UnitOfWork(db),
            new FixedClock(new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero)));
    }

    private static UpdateEntryCommand Command(Seed s, bool apply, string description = "Internet") => new()
    {
        WorkspaceId = s.WorkspaceId, EntryId = s.EntryId, GroupId = s.GroupId,
        Description = description, Amount = 130m, DueDay = 10, Notes = null,
        ApplyAmountToFollowing = apply
    };

    private static Task<List<Entry>> EntriesAsync(AppDbContext db, int year, int month) =>
        db.Entries.Where(e => e.Month!.Reference == new DateOnly(year, month, 1)).OrderBy(e => e.Id).ToListAsync();

    [Fact(DisplayName = "Novo valor vai para as cópias em aberto dos meses seguintes")]
    public async Task AppliesToFollowingCopies()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db).Handle(Command(s, apply: true), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var december = await EntriesAsync(s.Db, 2026, 12);
        Assert.Equal(130m, december[0].Amount);
        Assert.Equal("plano novo", december[0].Notes);
        Assert.Equal(130m, Assert.Single(await EntriesAsync(s.Db, 2027, 1)).Amount);
    }

    [Fact(DisplayName = "Meses anteriores, fechados, cópias pagas e de outro grupo não mudam")]
    public async Task LeavesOthersUntouched()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Command(s, apply: true), CancellationToken.None);

        Assert.Equal(100m, Assert.Single(await EntriesAsync(s.Db, 2026, 10)).Amount);
        var december = await EntriesAsync(s.Db, 2026, 12);
        Assert.Equal(100m, december[1].Amount);
        Assert.Equal(100m, december[2].Amount);
        Assert.Equal(100m, Assert.Single(await EntriesAsync(s.Db, 2027, 2)).Amount);
    }

    [Fact(DisplayName = "Sem a opção, só o mês editado muda")]
    public async Task WithoutOption_OnlyThisMonth()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Command(s, apply: false), CancellationToken.None);

        Assert.Equal(130m, Assert.Single(await EntriesAsync(s.Db, 2026, 11)).Amount);
        Assert.Equal(100m, Assert.Single(await EntriesAsync(s.Db, 2027, 1)).Amount);
    }

    [Fact(DisplayName = "Renomear na mesma edição ainda acha as cópias pelo nome antigo")]
    public async Task RenamedInSameEdit_FindsByPreviousName()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Command(s, apply: true, description: "Internet fibra"), CancellationToken.None);

        var january = Assert.Single(await EntriesAsync(s.Db, 2027, 1));
        Assert.Equal(130m, january.Amount);
        Assert.Equal("Internet", january.Description);
    }

    [Fact(DisplayName = "Lista as cópias que receberiam o novo valor")]
    public async Task Query_ListsCopies()
    {
        var s = await SeedAsync();
        var currentUser = CurrentUser();
        var handler = new ListFollowingCopiesQueryHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(s.Db), currentUser.Object),
            new EntryRepository(s.Db), new MonthRepository(s.Db));

        var result = await handler.Handle(new ListFollowingCopiesQuery { WorkspaceId = s.WorkspaceId, EntryId = s.EntryId }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([(2026, 12), (2027, 1)], result.Value!.Select(c => (c.Year, c.Month)));
    }
}
