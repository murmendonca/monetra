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

/// <summary>Editar um lançamento avulso (ex.: "parcela 6/10" vindo da planilha) e transformá-lo em parcelamento.</summary>
public class ConvertEntryToInstallmentsTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private record Seed(AppDbContext Db, int WorkspaceId, int GroupId, int EntryId);

    /// <summary>Outubro, novembro (com "Empréstimo" avulso, parcela 6/10) e dezembro abertos.</summary>
    private static async Task<Seed> SeedAsync(bool decemberHasCopy = false)
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Lançamentos variáveis");
        var october = new Month(workspace.Id, 2026, 10);
        october.AddEntry(group, "Empréstimo", 500m, 10, "parcela 5/10", Owner);
        var november = new Month(workspace.Id, 2026, 11);
        var entry = november.AddEntry(group, "Empréstimo", 500m, 10, "parcela 6/10", Owner);
        var december = new Month(workspace.Id, 2026, 12);
        if (decemberHasCopy)
            december.AddEntry(group, "empréstimo ", 500m, 10, "parcela 7/10", Owner);

        db.Months.AddRange(october, november, december);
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

    private static UpdateEntryCommand Command(Seed s, int? current = 6, int? total = 10) => new()
    {
        WorkspaceId = s.WorkspaceId, EntryId = s.EntryId, GroupId = s.GroupId,
        Description = "Empréstimo", Amount = 500m, DueDay = 10, Notes = null,
        CurrentInstallment = current, TotalInstallments = total
    };

    private static Task<List<Entry>> EntriesAsync(AppDbContext db, int year, int month) =>
        db.Entries.Where(e => e.Month!.Reference == new DateOnly(year, month, 1)).ToListAsync();

    [Fact(DisplayName = "Lançamento avulso vira a parcela 6/10 e a 7/10 entra no mês seguinte")]
    public async Task Converts_AndAddsNextInstallment()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db).Handle(Command(s), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(6, result.Value!.InstallmentNumber);
        Assert.Equal(10, result.Value.InstallmentTotal);

        var plan = await s.Db.InstallmentPlans.SingleAsync();
        Assert.Equal(new DateOnly(2026, 11, 1), plan.FirstMonth);
        Assert.Equal(6, plan.FirstInstallmentNumber);

        var december = Assert.Single(await EntriesAsync(s.Db, 2026, 12));
        Assert.Equal(7, december.InstallmentNumber);
        Assert.Equal(plan.Id, december.InstallmentPlanId);
    }

    [Fact(DisplayName = "Meses anteriores não mudam")]
    public async Task PreviousMonths_Untouched()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Command(s), CancellationToken.None);

        var october = Assert.Single(await EntriesAsync(s.Db, 2026, 10));
        Assert.Null(october.InstallmentPlanId);
    }

    [Fact(DisplayName = "Cópia avulsa no mês seguinte (da planilha) vira a parcela, sem lançamento em dobro")]
    public async Task LinksExistingCopy_InsteadOfDuplicating()
    {
        var s = await SeedAsync(decemberHasCopy: true);

        await Handler(s.Db).Handle(Command(s), CancellationToken.None);

        var december = Assert.Single(await EntriesAsync(s.Db, 2026, 12));
        Assert.Equal(7, december.InstallmentNumber);
        Assert.NotNull(december.InstallmentPlanId);
        Assert.Null(december.Notes);
    }

    [Fact(DisplayName = "Renomeado e com valor novo na conversão: a cópia vira a parcela, sem lançamento em dobro")]
    public async Task RenamedOnConversion_LinksCopyByPreviousName()
    {
        var s = await SeedAsync(decemberHasCopy: true);
        var command = Command(s);
        command.Description = "Cred Amigo Murilo";
        command.Amount = 530m;

        await Handler(s.Db).Handle(command, CancellationToken.None);

        var december = Assert.Single(await EntriesAsync(s.Db, 2026, 12));
        Assert.Equal(7, december.InstallmentNumber);
        Assert.Equal("Cred Amigo Murilo", december.Description);
        Assert.Equal(530m, december.Amount);
    }

    [Fact(DisplayName = "Última parcela não lança nada nos meses seguintes")]
    public async Task LastInstallment_AddsNothingAfter()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db).Handle(Command(s, current: 10, total: 10), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(await EntriesAsync(s.Db, 2026, 12));
    }

    [Fact(DisplayName = "Parcela que já é de um parcelamento não vira outro")]
    public async Task AlreadyInstallment_Fails()
    {
        var s = await SeedAsync();
        await Handler(s.Db).Handle(Command(s), CancellationToken.None);
        s.Db.ChangeTracker.Clear();

        var result = await Handler(s.Db).Handle(Command(s), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(1, await s.Db.InstallmentPlans.CountAsync());
    }

    [Fact(DisplayName = "Sem parcela informada, a edição continua igual")]
    public async Task WithoutInstallments_JustUpdates()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db).Handle(Command(s, current: null, total: null), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(await s.Db.InstallmentPlans.AnyAsync());
        Assert.Empty(await EntriesAsync(s.Db, 2026, 12));
    }

    [Theory(DisplayName = "Validação da parcela atual e do total")]
    [InlineData(6, null, false)]
    [InlineData(null, 10, false)]
    [InlineData(11, 10, false)]
    [InlineData(0, 10, false)]
    [InlineData(1, 1, false)]
    [InlineData(6, 10, true)]
    public void Validates(int? current, int? total, bool valid)
    {
        var command = new UpdateEntryCommand { GroupId = 1, Description = "X", Amount = 10m, CurrentInstallment = current, TotalInstallments = total };

        Assert.Equal(valid, new UpdateEntryCommandValidator().Validate(command).IsValid);
    }
}
