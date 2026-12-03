using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Recurrences;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;

namespace Monetra.UnitTests.Application;

public class RecurrenceMonthsTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private static async Task<(AppDbContext Db, int WorkspaceId, int GroupId)> SeedAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        db.Profiles.Add(new Profile(Owner, "dono@exemplo.com", "Dono"));
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var group = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Kind == EntryKind.Expense);
        return (db, workspace.Id, group.Id);
    }

    private static async Task<(RecurrenceResponseLike Response, DateOnly? EndWhenApplied)> CreateAsync(int? months)
    {
        var (db, workspaceId, groupId) = await SeedAsync();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(Owner);

        // O fim precisa estar definido antes de lançar nos meses já abertos.
        DateOnly? endWhenApplied = null;
        var generator = new Mock<IMonthEntryGenerator>();
        generator.Setup(g => g.ApplyToOpenMonthsAsync(It.IsAny<Recurrence>(), Owner, It.IsAny<CancellationToken>()))
            .Callback<Recurrence, Guid, CancellationToken>((r, _, _) => endWhenApplied = r.EndMonth)
            .ReturnsAsync(0);

        var handler = new CreateRecurrenceCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object),
            new CategoryRepository(db), new GroupRepository(db), new RecurrenceRepository(db),
            generator.Object, currentUser.Object, new UnitOfWork(db), TimeProvider.System);

        var result = await handler.Handle(new CreateRecurrenceCommand
        {
            WorkspaceId = workspaceId, GroupId = groupId, Description = "Academia", Amount = 200m,
            StartYear = 2026, StartMonth = 11, Months = months,
        }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        return (new RecurrenceResponseLike(result.Value!.EndYear, result.Value.EndMonth), endWhenApplied);
    }

    private record RecurrenceResponseLike(int? EndYear, int? EndMonth);

    [Fact(DisplayName = "Repetir por 3 meses termina no terceiro mês, virando o ano")]
    public async Task Months_SetsEnd()
    {
        var (response, endWhenApplied) = await CreateAsync(3);

        Assert.Equal(2027, response.EndYear);
        Assert.Equal(1, response.EndMonth);
        Assert.Equal(new DateOnly(2027, 1, 1), endWhenApplied);
    }

    [Fact(DisplayName = "Sem quantidade de meses o fixo não tem fim")]
    public async Task NoMonths_NoEnd()
    {
        var (response, endWhenApplied) = await CreateAsync(null);

        Assert.Null(response.EndYear);
        Assert.Null(endWhenApplied);
    }

    [Fact(DisplayName = "Quantidade de meses fora do limite é recusada")]
    public void Months_Validated()
    {
        var validator = new CreateRecurrenceCommandValidator();
        var command = new CreateRecurrenceCommand { GroupId = 1, Description = "Academia", Amount = 1, StartYear = 2026, StartMonth = 1, Months = 0 };

        Assert.False(validator.Validate(command).IsValid);
        Assert.True(validator.Validate(new CreateRecurrenceCommand { GroupId = 1, Description = "Academia", Amount = 1, StartYear = 2026, StartMonth = 1, Months = 3 }).IsValid);
    }
}
