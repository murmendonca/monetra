using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Workspaces;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;

namespace Monetra.UnitTests.Application;

public class ClearWorkspaceMonthsTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Editor = Guid.NewGuid();

    private record Seed(AppDbContext Db, int WorkspaceId, int OtherWorkspaceId);

    /// <summary>Espaço com dois meses (lançamentos, compra de cartão, anotação), um fixo, um parcelamento, categoria e cartão; e outro espaço com um mês.</summary>
    private static async Task<Seed> SeedAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        var other = new Workspace("Outro", Owner);
        db.Workspaces.AddRange(workspace, other);
        await db.SaveChangesAsync();
        db.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, Editor, WorkspaceRole.Editor));

        var groups = await db.Groups.Where(g => g.WorkspaceId == workspace.Id).ToListAsync();
        var family = groups.Single(g => g.Name == "Contas de casa");
        var cardsGroup = groups.Single(g => g.Name == "Cartões");
        var card = new Card(cardsGroup, "Nubank", null, 10, false);
        db.Cards.Add(card);
        db.Categories.Add(new Category(workspace.Id, "Mercado"));

        var recurrence = new Recurrence(family, "Escola", 800m, 5, null, new DateOnly(2026, 11, 1), Owner);
        var plan = new InstallmentPlan(family, "Geladeira", 300m, 10, 1, new DateOnly(2026, 11, 1), 15, null, Owner);
        db.Recurrences.Add(recurrence);
        db.InstallmentPlans.Add(plan);

        foreach (var m in new[] { 11, 12 })
        {
            var month = new Month(workspace.Id, 2026, m);
            month.AddEntry(family, "Luz", 200m, 15, null, Owner);
            month.ApplyRecurrence(recurrence, Owner);
            month.ApplyInstallment(plan, Owner);
            month.ApplyCard(card, Owner);
            month.FindBill(card)!.AddPurchase("Mercado", 150m, null, Owner);
            month.AddNote(null, "anotação", Owner);
            db.Months.Add(month);
        }

        var otherGroup = await db.Groups.FirstAsync(g => g.WorkspaceId == other.Id && g.Name == "Contas de casa");
        var otherMonth = new Month(other.Id, 2026, 11);
        otherMonth.AddEntry(otherGroup, "Aluguel", 1000m, 10, null, Owner);
        db.Months.Add(otherMonth);

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return new Seed(db, workspace.Id, other.Id);
    }

    private static ClearWorkspaceMonthsCommandHandler Handler(AppDbContext db, Guid userId)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(userId);
        return new ClearWorkspaceMonthsCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object),
            new MonthRepository(db), new RecurrenceRepository(db), new InstallmentPlanRepository(db), new UnitOfWork(db));
    }

    [Fact(DisplayName = "Dono apaga todos os meses, com lançamentos, compras e anotações; grupos, categorias e cartões ficam")]
    public async Task Owner_ClearsMonths_KeepsSetup()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db, Owner).Handle(new ClearWorkspaceMonthsCommand { WorkspaceId = s.WorkspaceId }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Months);
        Assert.False(await s.Db.Months.AnyAsync(m => m.WorkspaceId == s.WorkspaceId));
        Assert.False(await s.Db.Entries.AnyAsync(e => e.WorkspaceId == s.WorkspaceId));
        Assert.False(await s.Db.Set<CardPurchase>().AnyAsync());
        Assert.False(await s.Db.Set<MonthNote>().AnyAsync());

        Assert.True(await s.Db.Groups.AnyAsync(g => g.WorkspaceId == s.WorkspaceId));
        Assert.True(await s.Db.Categories.AnyAsync(c => c.WorkspaceId == s.WorkspaceId));
        Assert.True(await s.Db.Cards.AnyAsync(c => c.WorkspaceId == s.WorkspaceId));
    }

    [Fact(DisplayName = "Sem a opção, fixos e parcelamentos ficam cadastrados")]
    public async Task WithoutTemplates_KeepsRecurrencesAndPlans()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db, Owner).Handle(new ClearWorkspaceMonthsCommand { WorkspaceId = s.WorkspaceId }, CancellationToken.None);

        Assert.Equal(0, result.Value!.Recurrences);
        Assert.Equal(1, await s.Db.Recurrences.CountAsync());
        Assert.Equal(1, await s.Db.InstallmentPlans.CountAsync());
    }

    [Fact(DisplayName = "Com a opção, fixos e parcelamentos também são apagados")]
    public async Task WithTemplates_RemovesRecurrencesAndPlans()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db, Owner).Handle(new ClearWorkspaceMonthsCommand { WorkspaceId = s.WorkspaceId, IncludeTemplates = true }, CancellationToken.None);

        Assert.Equal(1, result.Value!.Recurrences);
        Assert.Equal(1, result.Value.InstallmentPlans);
        Assert.False(await s.Db.Recurrences.AnyAsync());
        Assert.False(await s.Db.InstallmentPlans.AnyAsync());
    }

    [Fact(DisplayName = "Outros espaços não são afetados")]
    public async Task OtherWorkspace_Untouched()
    {
        var s = await SeedAsync();

        await Handler(s.Db, Owner).Handle(new ClearWorkspaceMonthsCommand { WorkspaceId = s.WorkspaceId, IncludeTemplates = true }, CancellationToken.None);

        Assert.True(await s.Db.Entries.AnyAsync(e => e.WorkspaceId == s.OtherWorkspaceId));
    }

    [Fact(DisplayName = "Editor não pode apagar os meses")]
    public async Task Editor_Forbidden()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db, Editor).Handle(new ClearWorkspaceMonthsCommand { WorkspaceId = s.WorkspaceId }, CancellationToken.None);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        Assert.Equal(2, await s.Db.Months.CountAsync(m => m.WorkspaceId == s.WorkspaceId));
    }
}
