using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;

namespace Monetra.UnitTests.Application;

public class WorkspaceAccessServiceTests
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

    private static WorkspaceAccessService ServiceFor(AppDbContext db, Guid userId)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(userId);
        return new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object);
    }

    [Fact(DisplayName = "Dono tem acesso a ações de dono")]
    public async Task Owner_HasOwnerAccess()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await ServiceFor(db, Owner).EnsureRoleAsync(workspaceId, WorkspaceRole.Owner);

        Assert.True(result.IsSuccess);
    }

    [Fact(DisplayName = "Quem não é membro recebe 'não encontrado'")]
    public async Task NonMember_GetsNotFound()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await ServiceFor(db, Guid.NewGuid()).EnsureRoleAsync(workspaceId, WorkspaceRole.Viewer);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact(DisplayName = "Leitor não pode executar ação de editor")]
    public async Task Viewer_CannotEdit()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await ServiceFor(db, Viewer).EnsureRoleAsync(workspaceId, WorkspaceRole.Editor);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
    }
}
