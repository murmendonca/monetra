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

/// <summary>Trocar o grupo ou a categoria de um lançamento vale para os meses abertos seguintes também.</summary>
public class MoveGroupFollowingTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private record Seed(AppDbContext Db, int WorkspaceId, int FromGroupId, int ToGroupId, int InternetId, int RentId, int RecurrenceId);

    /// <summary>
    /// Outubro fechado; novembro, dezembro e janeiro abertos. "Internet" avulso em todos (dezembro já pago) e "Aluguel"
    /// fixo a partir de outubro, ambos em "Contas de casa". Há também uma "Internet" em outro grupo em dezembro.
    /// </summary>
    private static async Task<Seed> SeedAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var from = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Contas de casa");
        var to = new Group(workspace.Id, "Casa e Carro", Monetra.Domain.Enums.EntryKind.Expense, 100);
        var other = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Lançamentos variáveis");
        db.Groups.Add(to);
        var rent = new Recurrence(from, "Aluguel", 2000m, 5, null, new DateOnly(2026, 10, 1), Owner);
        db.Recurrences.Add(rent);
        await db.SaveChangesAsync();

        var months = new List<Month>();
        Entry? november = null;
        foreach (var (year, month) in new[] { (2026, 10), (2026, 11), (2026, 12), (2027, 1) })
        {
            var m = new Month(workspace.Id, year, month);
            var internet = m.AddEntry(from, "Internet", 120m, 10, null, Owner);
            if (month == 11) november = internet;
            if (month == 12)
            {
                internet.MarkPaid(new DateOnly(2026, 12, 10), Owner);
                m.AddEntry(other, "Internet", 50m, null, null, Owner);
            }
            m.ApplyRecurrence(rent, Owner);
            months.Add(m);
        }

        db.Months.AddRange(months);
        await db.SaveChangesAsync();
        months[0].Close(DateTime.UtcNow);
        await db.SaveChangesAsync();

        var rentNovember = months[1].Entries.Single(e => e.RecurrenceId == rent.Id);
        db.ChangeTracker.Clear();
        return new Seed(db, workspace.Id, from.Id, to.Id, november!.Id, rentNovember.Id, rent.Id);
    }

    private static UpdateEntryCommandHandler Handler(AppDbContext db)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(Owner);
        return new UpdateEntryCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object),
            new CategoryRepository(db), new EntryRepository(db), new GroupRepository(db),
            new InstallmentPlanRepository(db), new MonthRepository(db), new RecurrenceRepository(db),
            new MonthEntryGenerator(new RecurrenceRepository(db), new InstallmentPlanRepository(db), new CardRepository(db), new MonthRepository(db)),
            currentUser.Object, new UnitOfWork(db),
            new FixedClock(new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero)));
    }

    private static UpdateEntryCommand Move(Seed s, int entryId, string description, decimal amount, int groupId, int? categoryId = null,
        int? dueDay = null) => new()
    {
        WorkspaceId = s.WorkspaceId, EntryId = entryId, GroupId = groupId,
        Description = description, Amount = amount, DueDay = dueDay, Notes = null, CategoryId = categoryId
    };

    private static Task<int> CategoryAsync(AppDbContext db, string name) =>
        db.Categories.Where(c => c.Name == name).Select(c => c.Id).FirstAsync();

    private static Task<List<Entry>> EntriesAsync(AppDbContext db, string description) =>
        db.Entries.Include(e => e.Month).Where(e => e.Description == description).OrderBy(e => e.Month!.Reference).ToListAsync();

    [Fact(DisplayName = "Avulso: as cópias dos meses abertos seguintes vão junto, pagas também")]
    public async Task Standalone_MovesFollowingCopies()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db).Handle(Move(s, s.InternetId, "Internet", 120m, s.ToGroupId), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var internet = await EntriesAsync(s.Db, "Internet");
        var ours = internet.Where(e => e.Amount == 120m).ToList();
        Assert.Equal(s.FromGroupId, ours[0].GroupId); // outubro, fechado e anterior
        Assert.All(ours.Skip(1), e => Assert.Equal(s.ToGroupId, e.GroupId));
        Assert.True(ours[2].IsPaid);
        // A "Internet" de outro grupo não é cópia desta e fica onde está.
        Assert.NotEqual(s.ToGroupId, internet.Single(e => e.Amount == 50m).GroupId);
    }

    [Fact(DisplayName = "Fixo: o fixo e os lançamentos dele nos meses seguintes mudam de grupo")]
    public async Task Recurring_MovesTemplateAndFollowing()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Move(s, s.RentId, "Aluguel", 2000m, s.ToGroupId), CancellationToken.None);

        Assert.Equal(s.ToGroupId, (await s.Db.Recurrences.SingleAsync()).GroupId);
        var rent = await EntriesAsync(s.Db, "Aluguel");
        Assert.Equal(s.FromGroupId, rent[0].GroupId);
        Assert.All(rent.Skip(1), e => Assert.Equal(s.ToGroupId, e.GroupId));
    }

    [Fact(DisplayName = "Sem trocar o grupo, os meses seguintes não mudam")]
    public async Task SameGroup_LeavesFollowing()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Move(s, s.InternetId, "Internet", 130m, s.FromGroupId), CancellationToken.None);

        Assert.All(await EntriesAsync(s.Db, "Internet"), e => Assert.NotEqual(s.ToGroupId, e.GroupId));
    }

    [Fact(DisplayName = "Categoria em avulso: as cópias dos meses abertos seguintes recebem a categoria")]
    public async Task Category_Standalone_AppliesToFollowingCopies()
    {
        var s = await SeedAsync();
        var housing = await CategoryAsync(s.Db, "Contas da casa");

        await Handler(s.Db).Handle(Move(s, s.InternetId, "Internet", 120m, s.FromGroupId, housing), CancellationToken.None);

        var ours = (await EntriesAsync(s.Db, "Internet")).Where(e => e.Amount == 120m).ToList();
        Assert.Null(ours[0].CategoryId); // outubro, anterior e fechado
        Assert.All(ours.Skip(1), e => Assert.Equal(housing, e.CategoryId));
        Assert.Null((await EntriesAsync(s.Db, "Internet")).Single(e => e.Amount == 50m).CategoryId);
    }

    [Fact(DisplayName = "Categoria em fixo: o fixo e os lançamentos dele nos meses seguintes recebem a categoria")]
    public async Task Category_Recurring_AppliesToTemplateAndFollowing()
    {
        var s = await SeedAsync();
        var housing = await CategoryAsync(s.Db, "Moradia");

        await Handler(s.Db).Handle(Move(s, s.RentId, "Aluguel", 2000m, s.FromGroupId, housing), CancellationToken.None);

        Assert.Equal(housing, (await s.Db.Recurrences.SingleAsync()).CategoryId);
        var rent = await EntriesAsync(s.Db, "Aluguel");
        Assert.Null(rent[0].CategoryId);
        Assert.All(rent.Skip(1), e => Assert.Equal(housing, e.CategoryId));
        Assert.All(rent, e => Assert.Equal(s.FromGroupId, e.GroupId));
    }

    [Fact(DisplayName = "Avulso que vira fixo nos meses seguintes: o fixo também recebe a categoria e o grupo")]
    public async Task Standalone_ThatBecomesRecurringLater_UpdatesRecurrence()
    {
        var s = await SeedAsync();
        // "Internet" vira fixo a partir de janeiro: dezembro e janeiro passam a ter o lançamento do fixo no lugar da cópia.
        var group = await s.Db.Groups.SingleAsync(g => g.Id == s.FromGroupId);
        var internetFixed = new Recurrence(group, "Internet", 120m, 10, null, new DateOnly(2027, 1, 1), Owner);
        s.Db.Recurrences.Add(internetFixed);
        var january = await s.Db.Months.Include(m => m.Entries).SingleAsync(m => m.Reference == new DateOnly(2027, 1, 1));
        s.Db.Entries.Remove(january.Entries.Single(e => e.Description == "Internet"));
        await s.Db.SaveChangesAsync();
        january.ApplyRecurrence(internetFixed, Owner);
        await s.Db.SaveChangesAsync();
        s.Db.ChangeTracker.Clear();
        var housing = await CategoryAsync(s.Db, "Contas da casa");

        await Handler(s.Db).Handle(Move(s, s.InternetId, "Internet", 120m, s.ToGroupId, housing), CancellationToken.None);

        var recurrence = await s.Db.Recurrences.SingleAsync(r => r.Description == "Internet");
        Assert.Equal(housing, recurrence.CategoryId);
        Assert.Equal(s.ToGroupId, recurrence.GroupId);
        var januaryEntry = (await EntriesAsync(s.Db, "Internet")).Single(e => e.RecurrenceId == recurrence.Id);
        Assert.Equal(housing, januaryEntry.CategoryId);
        Assert.Equal(s.ToGroupId, januaryEntry.GroupId);
    }

    [Fact(DisplayName = "Vencimento em avulso: as cópias em aberto dos meses seguintes mudam; as pagas ficam")]
    public async Task DueDay_Standalone_AppliesToUnpaidCopies()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Move(s, s.InternetId, "Internet", 120m, s.FromGroupId, dueDay: 15), CancellationToken.None);

        var ours = (await EntriesAsync(s.Db, "Internet")).Where(e => e.Amount == 120m).ToList();
        Assert.Equal(10, ours[0].DueDay); // outubro
        Assert.Equal(15, ours[1].DueDay); // novembro, o editado
        Assert.Equal(10, ours[2].DueDay); // dezembro, já pago
        Assert.Equal(15, ours[3].DueDay); // janeiro
    }

    [Fact(DisplayName = "Vencimento em fixo: o fixo e os lançamentos dele em aberto nos meses seguintes mudam")]
    public async Task DueDay_Recurring_AppliesToTemplateAndFollowing()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Move(s, s.RentId, "Aluguel", 2000m, s.FromGroupId, dueDay: 7), CancellationToken.None);

        Assert.Equal(7, (await s.Db.Recurrences.SingleAsync()).DueDay);
        var rent = await EntriesAsync(s.Db, "Aluguel");
        Assert.Equal(5, rent[0].DueDay);
        Assert.All(rent.Skip(1), e => Assert.Equal(7, e.DueDay));
    }
}
