using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Groups;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;

namespace Monetra.UnitTests.Application;

public class GroupTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Viewer = Guid.NewGuid();

    private static async Task<(AppDbContext Db, int WorkspaceId)> SeedAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        db.Profiles.AddRange(new Profile(Owner, "dono@exemplo.com", "Dono"), new Profile(Viewer, "leitor@exemplo.com", "Leitor"));
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        db.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, Viewer, WorkspaceRole.Viewer));
        await db.SaveChangesAsync();

        return (db, workspace.Id);
    }

    private static WorkspaceAccessService Access(AppDbContext db, Guid userId)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(userId);
        return new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object);
    }

    [Fact(DisplayName = "Novo grupo entra no fim da lista")]
    public async Task Create_AppendsToEnd()
    {
        var (db, workspaceId) = await SeedAsync();
        var lastOrder = await db.Groups.Where(g => g.WorkspaceId == workspaceId).MaxAsync(g => g.SortOrder);

        var result = await new CreateGroupCommandHandler(Access(db, Owner), new GroupRepository(db), new UnitOfWork(db))
            .Handle(new CreateGroupCommand { WorkspaceId = workspaceId, Name = "  Saúde ", Kind = EntryKind.Expense }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Saúde", result.Value!.Name);
        Assert.True(result.Value.SortOrder > lastOrder);
    }

    [Fact(DisplayName = "Leitor não cria grupo")]
    public async Task Viewer_CannotCreate()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await new CreateGroupCommandHandler(Access(db, Viewer), new GroupRepository(db), new UnitOfWork(db))
            .Handle(new CreateGroupCommand { WorkspaceId = workspaceId, Name = "Saúde", Kind = EntryKind.Expense }, CancellationToken.None);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
    }

    [Fact(DisplayName = "Renomear e desativar mantém a posição do grupo")]
    public async Task Update_RenamesAndDeactivates()
    {
        var (db, workspaceId) = await SeedAsync();
        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspaceId && g.Name == "Lançamentos variáveis");

        var result = await new UpdateGroupCommandHandler(Access(db, Owner), new GroupRepository(db), new UnitOfWork(db))
            .Handle(new UpdateGroupCommand { WorkspaceId = workspaceId, GroupId = group.Id, Name = "Espécie", Active = false }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Espécie", result.Value!.Name);
        Assert.False(result.Value.Active);
        Assert.Equal(group.SortOrder, result.Value.SortOrder);
    }

    [Fact(DisplayName = "Reordenar segue a lista enviada")]
    public async Task Reorder_FollowsList()
    {
        var (db, workspaceId) = await SeedAsync();
        var ids = await db.Groups.Where(g => g.WorkspaceId == workspaceId).OrderBy(g => g.SortOrder).Select(g => g.Id).ToListAsync();
        ids.Reverse();

        var result = await new ReorderGroupsCommandHandler(Access(db, Owner), new GroupRepository(db), new UnitOfWork(db))
            .Handle(new ReorderGroupsCommand { WorkspaceId = workspaceId, GroupIds = ids }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var ordered = await db.Groups.Where(g => g.WorkspaceId == workspaceId).OrderBy(g => g.SortOrder).Select(g => g.Id).ToListAsync();
        Assert.Equal(ids, ordered);
    }

    [Fact(DisplayName = "Reordenar sem todos os grupos é recusado")]
    public async Task Reorder_RequiresAllGroups()
    {
        var (db, workspaceId) = await SeedAsync();
        var ids = await db.Groups.Where(g => g.WorkspaceId == workspaceId).Select(g => g.Id).Take(2).ToListAsync();

        var result = await new ReorderGroupsCommandHandler(Access(db, Owner), new GroupRepository(db), new UnitOfWork(db))
            .Handle(new ReorderGroupsCommand { WorkspaceId = workspaceId, GroupIds = ids }, CancellationToken.None);

        Assert.False(result.IsSuccess);
    }

    private static DeleteGroupCommandHandler DeleteHandler(AppDbContext db, Guid userId) =>
        new(Access(db, userId), new GroupRepository(db), new UnitOfWork(db));

    private static Task<Group> GroupAsync(AppDbContext db, int workspaceId, string name) =>
        db.Groups.SingleAsync(g => g.WorkspaceId == workspaceId && g.Name == name);

    [Fact(DisplayName = "Espaço novo nasce com grupos e categorias de uso comum")]
    public async Task NewWorkspace_HasCommonGroupsAndCategories()
    {
        var (db, workspaceId) = await SeedAsync();

        var groups = await db.Groups.Where(g => g.WorkspaceId == workspaceId).OrderBy(g => g.SortOrder).Select(g => g.Name).ToListAsync();
        Assert.Equal(["Entradas", "Contas de casa", "Alimentação", "Cartões", "Lançamentos variáveis"], groups);
        var categories = await db.Categories.Where(c => c.WorkspaceId == workspaceId).Select(c => c.Name).ToListAsync();
        Assert.Equal(Category.Defaults.Order(), categories.Order());
    }

    [Fact(DisplayName = "Grupo vazio é excluído direto")]
    public async Task Delete_EmptyGroup()
    {
        var (db, workspaceId) = await SeedAsync();
        var food = await GroupAsync(db, workspaceId, "Alimentação");

        var result = await DeleteHandler(db, Owner).Handle(new DeleteGroupCommand { WorkspaceId = workspaceId, GroupId = food.Id }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(await db.Groups.AnyAsync(g => g.Id == food.Id));
    }

    [Fact(DisplayName = "Grupo com lançamentos pede para onde eles vão")]
    public async Task Delete_WithEntries_RequiresTarget()
    {
        var (db, workspaceId) = await SeedAsync();
        var food = await GroupAsync(db, workspaceId, "Alimentação");
        var month = new Month(workspaceId, 2026, 12);
        month.AddEntry(food, "Mercado", 800m, 5, null, Owner);
        db.Months.Add(month);
        await db.SaveChangesAsync();

        var result = await DeleteHandler(db, Owner).Handle(new DeleteGroupCommand { WorkspaceId = workspaceId, GroupId = food.Id }, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("escolha para qual grupo", result.Errors.Single());
        Assert.True(await db.Groups.AnyAsync(g => g.Id == food.Id));
    }

    [Fact(DisplayName = "Excluir move lançamentos (até de mês fechado), fixos, parcelamentos e cartões para o grupo escolhido")]
    public async Task Delete_MovesEverythingToTarget()
    {
        var (db, workspaceId) = await SeedAsync();
        var cards = await GroupAsync(db, workspaceId, "Cartões");
        var variable = await GroupAsync(db, workspaceId, "Lançamentos variáveis");
        var card = new Card(cards, "Nubank", null, 10, false);
        db.Cards.Add(card);
        db.Recurrences.Add(new Recurrence(cards, "Anuidade", 30m, 10, null, new DateOnly(2026, 1, 1), Owner));
        db.InstallmentPlans.Add(new InstallmentPlan(cards, "Geladeira", 300m, 10, 1, new DateOnly(2026, 11, 1), 10, null, Owner));
        var november = new Month(workspaceId, 2026, 11);
        november.AddEntry(cards, "Fatura antiga", 500m, 10, null, Owner);
        november.Close(DateTime.UtcNow);
        db.Months.Add(november);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await DeleteHandler(db, Owner).Handle(
            new DeleteGroupCommand { WorkspaceId = workspaceId, GroupId = cards.Id, MoveToGroupId = variable.Id }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(await db.Groups.AnyAsync(g => g.Id == cards.Id));
        Assert.Equal(variable.Id, (await db.Entries.SingleAsync()).GroupId);
        Assert.Equal(variable.Id, (await db.Recurrences.SingleAsync()).GroupId);
        Assert.Equal(variable.Id, (await db.InstallmentPlans.SingleAsync()).GroupId);
        Assert.Equal(variable.Id, (await db.Cards.SingleAsync()).GroupId);
    }

    [Fact(DisplayName = "Não move lançamentos de despesa para um grupo de entrada")]
    public async Task Delete_TargetOfOtherKind_Fails()
    {
        var (db, workspaceId) = await SeedAsync();
        var food = await GroupAsync(db, workspaceId, "Alimentação");
        var income = await GroupAsync(db, workspaceId, "Entradas");
        var month = new Month(workspaceId, 2026, 12);
        month.AddEntry(food, "Mercado", 800m, 5, null, Owner);
        db.Months.Add(month);
        await db.SaveChangesAsync();

        var result = await DeleteHandler(db, Owner).Handle(
            new DeleteGroupCommand { WorkspaceId = workspaceId, GroupId = food.Id, MoveToGroupId = income.Id }, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("mesmo tipo", result.Errors.Single());
    }

    [Fact(DisplayName = "Não exclui o único grupo de entradas")]
    public async Task Delete_OnlyIncomeGroup_Fails()
    {
        var (db, workspaceId) = await SeedAsync();
        var income = await GroupAsync(db, workspaceId, "Entradas");

        var result = await DeleteHandler(db, Owner).Handle(new DeleteGroupCommand { WorkspaceId = workspaceId, GroupId = income.Id }, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("único grupo de entradas", result.Errors.Single());
    }

    [Fact(DisplayName = "Leitor não exclui grupo")]
    public async Task Viewer_CannotDelete()
    {
        var (db, workspaceId) = await SeedAsync();
        var food = await GroupAsync(db, workspaceId, "Alimentação");

        var result = await DeleteHandler(db, Viewer).Handle(new DeleteGroupCommand { WorkspaceId = workspaceId, GroupId = food.Id }, CancellationToken.None);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
    }
}
