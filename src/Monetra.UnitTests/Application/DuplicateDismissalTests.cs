using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Duplicates;
using Monetra.Application.Queries.Duplicates;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Exceptions;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;

namespace Monetra.UnitTests.Application;

/// <summary>"Não é repetido": pares de nomes que o site deixa de marcar como possível repetição.</summary>
public class DuplicateDismissalTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private static async Task<(AppDbContext Db, int WorkspaceId)> SeedAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();
        return (db, workspace.Id);
    }

    private static WorkspaceAccessService Access(AppDbContext db)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(Owner);
        return new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object);
    }

    private static DismissDuplicateCommandHandler Dismiss(AppDbContext db) => new(Access(db), new DuplicateDismissalRepository(db), new UnitOfWork(db));

    [Fact(DisplayName = "Marca o par e ele aparece na lista do espaço")]
    public async Task Dismiss_ThenList()
    {
        var (db, workspaceId) = await SeedAsync();

        var result = await Dismiss(db).Handle(new DismissDuplicateCommand { WorkspaceId = workspaceId, Key = "luz|luz" }, CancellationToken.None);
        var list = await new ListDuplicateDismissalsQueryHandler(Access(db), new DuplicateDismissalRepository(db))
            .Handle(new ListDuplicateDismissalsQuery { WorkspaceId = workspaceId }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("luz|luz", Assert.Single(list.Value!).Key);
    }

    [Fact(DisplayName = "Marcar o mesmo par duas vezes não duplica")]
    public async Task Dismiss_Twice_KeepsOne()
    {
        var (db, workspaceId) = await SeedAsync();

        var first = await Dismiss(db).Handle(new DismissDuplicateCommand { WorkspaceId = workspaceId, Key = "luz|luz" }, CancellationToken.None);
        var second = await Dismiss(db).Handle(new DismissDuplicateCommand { WorkspaceId = workspaceId, Key = " luz|luz " }, CancellationToken.None);

        Assert.Equal(first.Value!.Id, second.Value!.Id);
        Assert.Single(await db.DuplicateDismissals.ToListAsync());
    }

    [Fact(DisplayName = "Desfazer apaga a marcação")]
    public async Task Undo_Removes()
    {
        var (db, workspaceId) = await SeedAsync();
        var created = await Dismiss(db).Handle(new DismissDuplicateCommand { WorkspaceId = workspaceId, Key = "escola|escola maria" }, CancellationToken.None);

        var result = await new UndoDismissDuplicateCommandHandler(Access(db), new DuplicateDismissalRepository(db), new UnitOfWork(db))
            .Handle(new UndoDismissDuplicateCommand { WorkspaceId = workspaceId, DismissalId = created.Value!.Id }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(await db.DuplicateDismissals.ToListAsync());
    }

    [Theory(DisplayName = "Chave sem par é recusada")]
    [InlineData("")]
    [InlineData("luz")]
    public void InvalidKey_Throws(string key) =>
        Assert.Throws<DomainException>(() => new DuplicateDismissal(1, key));
}
