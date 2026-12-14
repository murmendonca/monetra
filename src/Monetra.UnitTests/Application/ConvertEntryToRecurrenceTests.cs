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

/// <summary>Editar um lançamento avulso e transformá-lo em fixo a partir do mês dele.</summary>
public class ConvertEntryToRecurrenceTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private record Seed(AppDbContext Db, int WorkspaceId, int GroupId, int EntryId);

    /// <summary>Outubro (com "Internet"), novembro (com "Internet", o editado), dezembro e janeiro abertos.</summary>
    private static async Task<Seed> SeedAsync(bool decemberHasCopy = false, bool decemberCopyPaid = false)
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Contas de casa");
        var october = new Month(workspace.Id, 2026, 10);
        october.AddEntry(group, "Internet", 120m, 10, null, Owner);
        var november = new Month(workspace.Id, 2026, 11);
        var entry = november.AddEntry(group, "Internet", 120m, 10, null, Owner);
        var december = new Month(workspace.Id, 2026, 12);
        if (decemberHasCopy)
        {
            var copy = december.AddEntry(group, "internet ", 125m, 12, "plano novo", Owner);
            if (decemberCopyPaid)
                copy.MarkPaid(new DateOnly(2026, 12, 5), Owner);
        }
        var january = new Month(workspace.Id, 2027, 1);

        db.Months.AddRange(october, november, december, january);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return new Seed(db, workspace.Id, group.Id, entry.Id);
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

    private static UpdateEntryCommand Command(Seed s, int? months = null, string description = "Internet") => new()
    {
        WorkspaceId = s.WorkspaceId, EntryId = s.EntryId, GroupId = s.GroupId,
        Description = description, Amount = 120m, DueDay = 10, Notes = null,
        MakeRecurring = true, RecurringMonths = months
    };

    private static Task<List<Entry>> EntriesAsync(AppDbContext db, int year, int month) =>
        db.Entries.Where(e => e.Month!.Reference == new DateOnly(year, month, 1)).ToListAsync();

    [Fact(DisplayName = "Lançamento avulso vira fixo e entra nos meses abertos seguintes")]
    public async Task Converts_AndAddsToFollowingMonths()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db).Handle(Command(s), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var recurrence = await s.Db.Recurrences.SingleAsync();
        Assert.Equal(new DateOnly(2026, 11, 1), recurrence.StartMonth);
        Assert.Null(recurrence.EndMonth);
        Assert.Equal(recurrence.Id, result.Value!.RecurrenceId);

        Assert.Equal(recurrence.Id, Assert.Single(await EntriesAsync(s.Db, 2026, 12)).RecurrenceId);
        Assert.Equal(recurrence.Id, Assert.Single(await EntriesAsync(s.Db, 2027, 1)).RecurrenceId);
        Assert.Null(Assert.Single(await EntriesAsync(s.Db, 2026, 10)).RecurrenceId);
    }

    [Fact(DisplayName = "Por alguns meses: o fixo para no último mês")]
    public async Task LimitedMonths_EndsAfter()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Command(s, months: 2), CancellationToken.None);

        var recurrence = await s.Db.Recurrences.SingleAsync();
        Assert.Equal(new DateOnly(2026, 12, 1), recurrence.EndMonth);
        Assert.Single(await EntriesAsync(s.Db, 2026, 12));
        Assert.Empty(await EntriesAsync(s.Db, 2027, 1));
    }

    [Theory(DisplayName = "Cópia avulsa no mês seguinte vira o fixo, sem lançamento em dobro")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LinksExistingCopy_InsteadOfDuplicating(bool paid)
    {
        var s = await SeedAsync(decemberHasCopy: true, decemberCopyPaid: paid);

        await Handler(s.Db).Handle(Command(s, description: "Internet fibra"), CancellationToken.None);

        var december = Assert.Single(await EntriesAsync(s.Db, 2026, 12));
        Assert.NotNull(december.RecurrenceId);
        Assert.Equal("Internet fibra", december.Description);
        Assert.Equal(125m, december.Amount);
        Assert.Equal(paid, december.IsPaid);
    }

    [Fact(DisplayName = "Lançamento que já é fixo não vira outro")]
    public async Task AlreadyRecurring_Fails()
    {
        var s = await SeedAsync();
        await Handler(s.Db).Handle(Command(s), CancellationToken.None);
        s.Db.ChangeTracker.Clear();

        var result = await Handler(s.Db).Handle(Command(s), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(1, await s.Db.Recurrences.CountAsync());
    }

    [Theory(DisplayName = "Validação do fixo")]
    [InlineData(true, null, null, true)]
    [InlineData(true, 12, null, true)]
    [InlineData(true, 0, null, false)]
    [InlineData(true, null, 10, false)]
    public void Validates(bool recurring, int? months, int? total, bool valid)
    {
        var command = new UpdateEntryCommand
        {
            GroupId = 1, Description = "X", Amount = 10m, MakeRecurring = recurring, RecurringMonths = months,
            CurrentInstallment = total is null ? null : 1, TotalInstallments = total
        };

        Assert.Equal(valid, new UpdateEntryCommandValidator().Validate(command).IsValid);
    }

    [Fact(DisplayName = "Virar fixo depois de já ter virado fixo num mês seguinte: não duplica, o fixo antigo é absorvido")]
    public async Task ConvertingEarlierMonth_AbsorbsLaterRecurrence()
    {
        var s = await SeedAsync();
        // Primeiro a "Internet" de dezembro (cópia avulsa) vira fixo, de dezembro em diante...
        var decemberMonth = await s.Db.Months.SingleAsync(m => m.Reference == new DateOnly(2026, 12, 1));
        var group = await s.Db.Groups.SingleAsync(g => g.Id == s.GroupId);
        var copy = decemberMonth.AddEntry(group, "Internet", 120m, 10, null, Owner);
        await s.Db.SaveChangesAsync();
        s.Db.ChangeTracker.Clear();

        var first = await Handler(s.Db).Handle(new UpdateEntryCommand
        {
            WorkspaceId = s.WorkspaceId, EntryId = copy.Id, GroupId = s.GroupId,
            Description = "Internet", Amount = 120m, DueDay = 10, MakeRecurring = true
        }, CancellationToken.None);
        Assert.True(first.IsSuccess);
        s.Db.ChangeTracker.Clear();

        // ...depois a de novembro vira fixo também.
        var second = await Handler(s.Db).Handle(Command(s), CancellationToken.None);
        Assert.True(second.IsSuccess);

        var recurrence = await s.Db.Recurrences.SingleAsync();
        Assert.Equal(new DateOnly(2026, 11, 1), recurrence.StartMonth);
        foreach (var (year, month) in new[] { (2026, 12), (2027, 1) })
        {
            var entries = await EntriesAsync(s.Db, year, month);
            Assert.Equal(recurrence.Id, Assert.Single(entries).RecurrenceId);
        }
    }
}
