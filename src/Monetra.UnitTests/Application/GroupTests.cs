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
        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspaceId && g.Name == "Dinheiro");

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
}
