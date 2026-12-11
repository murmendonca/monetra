using System.Text;
using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Import;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;
using Monetra.UnitTests.Importer;

namespace Monetra.UnitTests.Application;

/// <summary>Importação da planilha pelo site, com a planilha sintética dos testes do leitor (novembro/2026 com lançamentos, abril/2023 vazio).</summary>
public class SpreadsheetImportTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Viewer = Guid.NewGuid();
    private static readonly DateOnly November = new(2026, 11, 1);

    /// <summary>Relógio fixo: por padrão dezembro/2026, com novembro (o mês da planilha) já passado.</summary>
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly TimeProvider December = new FixedClock(new DateTimeOffset(2026, 12, 3, 15, 0, 0, TimeSpan.Zero));
    private static readonly TimeProvider October = new FixedClock(new DateTimeOffset(2026, 10, 15, 15, 0, 0, TimeSpan.Zero));

    private static async Task<(AppDbContext Db, int WorkspaceId)> SeedAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        // Espaço que já usa os blocos da planilha (os grupos padrão de espaços novos são outros).
        db.Groups.AddRange(
            new Group(workspace.Id, "Fixos Família", EntryKind.Expense, 100),
            new Group(workspace.Id, "Impostos", EntryKind.Expense, 110),
            new Group(workspace.Id, "Demais Despesas", EntryKind.Expense, 120),
            new Group(workspace.Id, "Dinheiro", EntryKind.Expense, 130));
        db.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, Viewer, WorkspaceRole.Viewer));
        await db.SaveChangesAsync();
        return (db, workspace.Id);
    }

    private static MemoryStream Spreadsheet()
    {
        var stream = new MemoryStream();
        SpreadsheetReaderTests.BuildWorkbook().SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    private static Mock<ICurrentUserService> UserMock(Guid userId)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(userId);
        return currentUser;
    }

    private static ImportSpreadsheetCommandHandler ImportHandler(AppDbContext db, Guid userId, TimeProvider? clock = null)
    {
        var currentUser = UserMock(userId).Object;
        return new ImportSpreadsheetCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser),
            new MonthRepository(db), new GroupRepository(db), currentUser, new UnitOfWork(db), clock ?? December);
    }

    private static PreviewSpreadsheetImportCommandHandler PreviewHandler(AppDbContext db, Guid userId, TimeProvider? clock = null) =>
        new(new WorkspaceAccessService(new WorkspaceMemberRepository(db), UserMock(userId).Object), new MonthRepository(db), new GroupRepository(db), clock ?? December);

    private static async Task<Month> AddMonthAsync(AppDbContext db, int workspaceId, bool closed = false)
    {
        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspaceId && g.Name == "Fixos Família");
        var month = new Month(workspaceId, November.Year, November.Month);
        month.AddEntry(group, "Lançado à mão", 10m, null, null, Owner);
        if (closed)
            month.Close(DateTime.UtcNow);
        db.Months.Add(month);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return month;
    }

    private static Task<List<string>> DescriptionsAsync(AppDbContext db, int workspaceId) =>
        db.Months.Where(m => m.WorkspaceId == workspaceId && m.Reference == November)
            .SelectMany(m => m.Entries).Select(e => e.Description).ToListAsync();

    [Fact(DisplayName = "Prévia mostra os meses sem gravar nada")]
    public async Task Preview_ListsMonths_WithoutSaving()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await PreviewHandler(db, Owner).Handle(new PreviewSpreadsheetImportCommand { WorkspaceId = workspaceId, File = Spreadsheet() }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var november = result.Value!.Months.Single(m => m is { Year: 2026, Month: 11 });
        Assert.Equal("new", november.Status);
        Assert.True(november.Entries > 0);
        Assert.Equal("empty", result.Value.Months.Single(m => m is { Year: 2023, Month: 4 }).Status);
        Assert.Contains(result.Value.SkippedSheets, s => s.SheetName == "Planilha1");
        Assert.False(await db.Months.AnyAsync());
    }

    private static async Task<Group> DeactivateAsync(AppDbContext db, int workspaceId, string name)
    {
        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspaceId && g.Name == name);
        group.Update(group.Name, group.SortOrder, active: false);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return group;
    }

    [Fact(DisplayName = "Prévia avisa, pelo nome, o grupo desativado que recebe lançamentos")]
    public async Task Preview_ListsInactiveGroups()
    {
        var (db, workspaceId) = await SeedAsync();
        await DeactivateAsync(db, workspaceId, "Fixos Família");

        var result = await PreviewHandler(db, Owner).Handle(new PreviewSpreadsheetImportCommand { WorkspaceId = workspaceId, File = Spreadsheet() }, CancellationToken.None);

        Assert.Equal(["Fixos Família"], result.Value!.InactiveGroups);
    }

    [Fact(DisplayName = "Importa no grupo desativado, que continua desativado")]
    public async Task Import_IntoInactiveGroup_KeepsItInactive()
    {
        var (db, workspaceId) = await SeedAsync();
        var family = await DeactivateAsync(db, workspaceId, "Fixos Família");

        var result = await ImportHandler(db, Owner).Handle(new ImportSpreadsheetCommand { WorkspaceId = workspaceId, File = Spreadsheet() }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(await db.Entries.AnyAsync(e => e.WorkspaceId == workspaceId && e.GroupId == family.Id));
        Assert.False((await db.Groups.SingleAsync(g => g.Id == family.Id)).Active);
        Assert.Equal(1, await db.Groups.CountAsync(g => g.WorkspaceId == workspaceId && g.Name == "Fixos Família"));
    }

    [Fact(DisplayName = "Lançar à mão em grupo desativado diz qual é o grupo")]
    public async Task AddEntry_InactiveGroup_NamesTheGroup()
    {
        var (db, workspaceId) = await SeedAsync();
        var family = await DeactivateAsync(db, workspaceId, "Fixos Família");
        var month = new Month(workspaceId, November.Year, November.Month);

        var error = Assert.Throws<Monetra.Domain.Exceptions.DomainException>(() => month.AddEntry(family, "Luz", 10m, null, null, Owner));

        Assert.Contains("“Fixos Família” está desativado", error.Message);
    }

    [Fact(DisplayName = "Prévia marca mês existente e mês fechado")]
    public async Task Preview_MarksExistingAndClosed()
    {
        var (db, workspaceId) = await SeedAsync();
        await AddMonthAsync(db, workspaceId, closed: true);

        var result = await PreviewHandler(db, Owner).Handle(new PreviewSpreadsheetImportCommand { WorkspaceId = workspaceId, File = Spreadsheet() }, CancellationToken.None);

        Assert.Equal("closed", result.Value!.Months.Single(m => m is { Year: 2026, Month: 11 }).Status);
    }

    [Fact(DisplayName = "Importa os meses novos com lançamentos, pagos e anotações; aba vazia é pulada")]
    public async Task Import_CreatesNewMonths()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await ImportHandler(db, Owner).Handle(new ImportSpreadsheetCommand { WorkspaceId = workspaceId, File = Spreadsheet() }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.Imported);
        Assert.Equal("aba sem lançamentos", result.Value.Months.Single(m => m is { Year: 2023, Month: 4 }).Reason);

        var month = await db.Months.Include(m => m.Entries).Include(m => m.Notes).SingleAsync(m => m.WorkspaceId == workspaceId);
        Assert.Equal(November, month.Reference);
        Assert.Contains(month.Entries, e => e.Description == "Aluguel" && e.IsPaid);
        Assert.Contains(month.Entries, e => e.Description == "Luz" && !e.IsPaid);
        Assert.NotEmpty(month.Notes);
    }

    [Fact(DisplayName = "Mês que já existe é pulado, sem mexer no que foi lançado")]
    public async Task Import_SkipsExistingMonth()
    {
        var (db, workspaceId) = await SeedAsync();
        await AddMonthAsync(db, workspaceId);

        var result = await ImportHandler(db, Owner).Handle(new ImportSpreadsheetCommand { WorkspaceId = workspaceId, File = Spreadsheet() }, CancellationToken.None);

        Assert.Equal(0, result.Value!.Imported);
        Assert.Equal("mês já existe no Monetra", result.Value.Months.Single(m => m is { Year: 2026, Month: 11 }).Reason);
        Assert.Equal(["Lançado à mão"], await DescriptionsAsync(db, workspaceId));
    }

    [Fact(DisplayName = "Com substituir, o mês existente é trocado pelo da planilha")]
    public async Task Import_ReplacesExistingMonth()
    {
        var (db, workspaceId) = await SeedAsync();
        await AddMonthAsync(db, workspaceId);

        var result = await ImportHandler(db, Owner).Handle(new ImportSpreadsheetCommand { WorkspaceId = workspaceId, File = Spreadsheet(), Replace = true }, CancellationToken.None);

        Assert.Equal(1, result.Value!.Replaced);
        var descriptions = await DescriptionsAsync(db, workspaceId);
        Assert.DoesNotContain("Lançado à mão", descriptions);
        Assert.Contains("Aluguel", descriptions);
        Assert.Equal(1, await db.Months.CountAsync(m => m.WorkspaceId == workspaceId));
    }

    [Fact(DisplayName = "Mês fechado nunca é substituído")]
    public async Task Import_NeverReplacesClosedMonth()
    {
        var (db, workspaceId) = await SeedAsync();
        await AddMonthAsync(db, workspaceId, closed: true);

        var result = await ImportHandler(db, Owner).Handle(new ImportSpreadsheetCommand { WorkspaceId = workspaceId, File = Spreadsheet(), Replace = true }, CancellationToken.None);

        Assert.Equal("mês fechado no Monetra", result.Value!.Months.Single(m => m is { Year: 2026, Month: 11 }).Reason);
        Assert.Equal(["Lançado à mão"], await DescriptionsAsync(db, workspaceId));
    }

    [Fact(DisplayName = "Grupo excluído do espaço é criado de novo para receber os lançamentos")]
    public async Task Import_RecreatesMissingGroup()
    {
        var (db, workspaceId) = await SeedAsync();
        db.Groups.Remove(await db.Groups.SingleAsync(g => g.WorkspaceId == workspaceId && g.Name == "Impostos"));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await ImportHandler(db, Owner).Handle(new ImportSpreadsheetCommand { WorkspaceId = workspaceId, File = Spreadsheet() }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var taxes = await db.Groups.SingleAsync(g => g.WorkspaceId == workspaceId && g.Name == "Impostos");
        Assert.Equal(EntryKind.Expense, taxes.Kind);
        Assert.True(taxes.SortOrder > await db.Groups.Where(g => g.WorkspaceId == workspaceId && g.Id != taxes.Id).MaxAsync(g => g.SortOrder));
    }

    [Fact(DisplayName = "Quem só visualiza não importa")]
    public async Task Viewer_CannotImport()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await ImportHandler(db, Viewer).Handle(new ImportSpreadsheetCommand { WorkspaceId = workspaceId, File = Spreadsheet() }, CancellationToken.None);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        Assert.False(await db.Months.AnyAsync());
    }

    [Fact(DisplayName = "Prévia marca os meses depois do atual como futuros")]
    public async Task Preview_MarksFutureMonths()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await PreviewHandler(db, Owner, October).Handle(new PreviewSpreadsheetImportCommand { WorkspaceId = workspaceId, File = Spreadsheet() }, CancellationToken.None);

        Assert.True(result.Value!.Months.Single(m => m is { Year: 2026, Month: 11 }).Future);
        Assert.False(result.Value.Months.Single(m => m is { Year: 2023, Month: 4 }).Future);
    }

    [Fact(DisplayName = "Só até o mês atual: meses futuros ficam de fora")]
    public async Task Import_OnlyUntilCurrentMonth_SkipsFuture()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await ImportHandler(db, Owner, October).Handle(
            new ImportSpreadsheetCommand { WorkspaceId = workspaceId, File = Spreadsheet(), OnlyUntilCurrentMonth = true }, CancellationToken.None);

        Assert.Equal(0, result.Value!.Imported);
        Assert.Equal("mês futuro", result.Value.Months.Single(m => m is { Year: 2026, Month: 11 }).Reason);
        Assert.False(await db.Months.AnyAsync());
    }

    [Fact(DisplayName = "O mês atual entra quando a importação vai só até ele")]
    public async Task Import_OnlyUntilCurrentMonth_KeepsCurrent()
    {
        var (db, workspaceId) = await SeedAsync();
        var november = new FixedClock(new DateTimeOffset(2026, 11, 20, 15, 0, 0, TimeSpan.Zero));

        var result = await ImportHandler(db, Owner, november).Handle(
            new ImportSpreadsheetCommand { WorkspaceId = workspaceId, File = Spreadsheet(), OnlyUntilCurrentMonth = true }, CancellationToken.None);

        Assert.Equal(1, result.Value!.Imported);
    }

    [Fact(DisplayName = "Arquivo que não é planilha vira mensagem de erro")]
    public async Task InvalidFile_ReturnsMessage()
    {
        var (db, workspaceId) = await SeedAsync();
        var file = new MemoryStream(Encoding.UTF8.GetBytes("não sou uma planilha"));

        var result = await PreviewHandler(db, Owner).Handle(new PreviewSpreadsheetImportCommand { WorkspaceId = workspaceId, File = file }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Errors, e => e.Contains(".xlsx"));
    }
}
