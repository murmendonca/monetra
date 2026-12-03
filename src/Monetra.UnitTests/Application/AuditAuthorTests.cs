using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;
using Monetra.Infra.Interceptors;

namespace Monetra.UnitTests.Application;

public class AuditAuthorTests
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Bia = Guid.NewGuid();

    private sealed class FakeUser : ICurrentUserService
    {
        public Guid? Id { get; set; }
        public Guid UserId => Id ?? throw new UnauthorizedAccessException();
        public string Email => string.Empty;
    }

    private static AppDbContext Db(FakeUser user) => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .AddInterceptors(new UpdateAuditSaveChangesInterceptor(TimeProvider.System, user))
        .Options);

    [Fact(DisplayName = "Ao salvar, grava quem criou e, na alteração seguinte, quem alterou")]
    public async Task Stamps_CreatedAndUpdatedBy()
    {
        var user = new FakeUser { Id = Ana };
        await using var db = Db(user);
        var workspace = new Workspace("Casa", Ana);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var category = new Category(workspace.Id, "Mercado");
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        Assert.Equal(Ana, category.CreatedBy);
        Assert.Equal(Ana, category.UpdatedBy);

        user.Id = Bia;
        category.Update("Supermercado", true);
        await db.SaveChangesAsync();
        Assert.Equal(Ana, category.CreatedBy);
        Assert.Equal(Bia, category.UpdatedBy);
    }

    [Fact(DisplayName = "Sem usuário logado (tarefa em segundo plano) a autoria fica como estava")]
    public async Task NoUser_KeepsAuthorship()
    {
        var user = new FakeUser { Id = Ana };
        await using var db = Db(user);
        var workspace = new Workspace("Casa", Ana);
        db.Workspaces.Add(workspace);
        var category = new Category(workspace.Id, "Mercado");
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        user.Id = null;
        category.Update("Feira", true);
        await db.SaveChangesAsync();
        Assert.Equal(Ana, category.UpdatedBy);
    }
}
