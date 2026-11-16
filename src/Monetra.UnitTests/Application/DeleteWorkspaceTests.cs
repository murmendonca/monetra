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

public class DeleteWorkspaceTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Editor = Guid.NewGuid();

    private static async Task<(AppDbContext Db, int WorkspaceId)> SeedAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        db.Profiles.AddRange(new Profile(Owner, "dono@exemplo.com", "Dono"), new Profile(Editor, "editor@exemplo.com", "Editor"));
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        db.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, Editor, WorkspaceRole.Editor));
        await db.SaveChangesAsync();

        return (db, workspace.Id);
    }

    private static DeleteWorkspaceCommandHandler HandlerFor(AppDbContext db, Guid userId)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(userId);
        return new DeleteWorkspaceCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object),
            new WorkspaceRepository(db),
            new UnitOfWork(db));
    }

    [Fact(DisplayName = "Dono exclui o espaço")]
    public async Task Owner_DeletesWorkspace()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await HandlerFor(db, Owner).Handle(new DeleteWorkspaceCommand { WorkspaceId = workspaceId }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(await db.Workspaces.AnyAsync(w => w.Id == workspaceId));
    }

    [Fact(DisplayName = "Editor não pode excluir o espaço")]
    public async Task Editor_CannotDelete()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await HandlerFor(db, Editor).Handle(new DeleteWorkspaceCommand { WorkspaceId = workspaceId }, CancellationToken.None);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        Assert.True(await db.Workspaces.AnyAsync(w => w.Id == workspaceId));
    }

    [Fact(DisplayName = "Quem não é membro recebe 'não encontrado' ao excluir")]
    public async Task NonMember_GetsNotFound()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await HandlerFor(db, Guid.NewGuid()).Handle(new DeleteWorkspaceCommand { WorkspaceId = workspaceId }, CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.True(await db.Workspaces.AnyAsync(w => w.Id == workspaceId));
    }
}
