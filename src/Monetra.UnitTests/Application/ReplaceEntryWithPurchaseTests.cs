using Microsoft.EntityFrameworkCore;
using Moq;
using Monetra.Application.Commands.Purchases;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Infra;
using Monetra.Infra.Context;
using Monetra.Infra.Repositories;

namespace Monetra.UnitTests.Application;

/// <summary>Lançar no cartão uma despesa que já estava avulsa no mês, trocando uma pela outra.</summary>
public class ReplaceEntryWithPurchaseTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private record Seed(AppDbContext Db, int WorkspaceId, int BillId, int EntryId, Group Group, Month Month);

    /// <summary>Dezembro com a fatura do Nubank e "Netflix" avulsa de R$ 55,90.</summary>
    private static async Task<Seed> SeedAsync(bool paid = false)
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var workspace = new Workspace("Casa", Owner);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var cards = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Cartões");
        var other = await db.Groups.FirstAsync(g => g.WorkspaceId == workspace.Id && g.Name == "Lançamentos variáveis");
        var card = new Card(cards, "Nubank", null, 10, false);
        db.Cards.Add(card);
        var december = new Month(workspace.Id, 2026, 12);
        december.ApplyCard(card, Owner);
        var netflix = december.AddEntry(other, "Netflix", 55.90m, 5, null, Owner);
        if (paid)
            netflix.MarkPaid(new DateOnly(2026, 12, 5), Owner);
        db.Months.Add(december);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var bill = await db.Entries.SingleAsync(e => e.CardId != null);
        return new Seed(db, workspace.Id, bill.Id, netflix.Id, other, december);
    }

    private static AddCardPurchaseCommandHandler Handler(AppDbContext db)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(Owner);
        var months = new MonthRepository(db);
        return new AddCardPurchaseCommandHandler(
            new WorkspaceAccessService(new WorkspaceMemberRepository(db), currentUser.Object),
            new CategoryRepository(db), new EntryRepository(db), new CardRepository(db), new InstallmentPlanRepository(db),
            new MonthEntryGenerator(new RecurrenceRepository(db), new InstallmentPlanRepository(db), new CardRepository(db), months),
            currentUser.Object, new UnitOfWork(db), new FixedClock(new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero)));
    }

    private static AddCardPurchaseCommand Command(Seed s, int? replaces) => new()
    {
        WorkspaceId = s.WorkspaceId, EntryId = s.BillId, Description = "Netflix", Amount = 55.90m, ReplacesEntryId = replaces
    };

    [Fact(DisplayName = "A compra entra na fatura e o avulso sai")]
    public async Task ReplacesStandaloneEntry()
    {
        var s = await SeedAsync();

        var result = await Handler(s.Db).Handle(Command(s, s.EntryId), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(await s.Db.Entries.AnyAsync(e => e.Id == s.EntryId));
        var purchase = Assert.Single(await s.Db.CardPurchases.ToListAsync());
        Assert.Equal("Netflix", purchase.Description);
        Assert.Equal(55.90m, (await s.Db.Entries.SingleAsync(e => e.Id == s.BillId)).Amount);
    }

    [Fact(DisplayName = "Sem substituir, os dois ficam (comportamento de antes)")]
    public async Task WithoutReplace_KeepsBoth()
    {
        var s = await SeedAsync();

        await Handler(s.Db).Handle(Command(s, null), CancellationToken.None);

        Assert.True(await s.Db.Entries.AnyAsync(e => e.Id == s.EntryId));
        Assert.Single(await s.Db.CardPurchases.ToListAsync());
    }

    [Fact(DisplayName = "Lançamento já pago não é substituído, e nada é gravado")]
    public async Task PaidEntry_Refused()
    {
        var s = await SeedAsync(paid: true);

        var result = await Handler(s.Db).Handle(Command(s, s.EntryId), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.True(await s.Db.Entries.AnyAsync(e => e.Id == s.EntryId));
        Assert.Empty(await s.Db.CardPurchases.ToListAsync());
    }

    [Fact(DisplayName = "Lançamento de outro mês não é substituído")]
    public async Task OtherMonth_Refused()
    {
        var s = await SeedAsync();
        var january = new Month(s.WorkspaceId, 2027, 1);
        var group = await s.Db.Groups.SingleAsync(g => g.Id == s.Group.Id);
        var other = january.AddEntry(group, "Netflix", 55.90m, 5, null, Owner);
        s.Db.Months.Add(january);
        await s.Db.SaveChangesAsync();
        s.Db.ChangeTracker.Clear();

        var result = await Handler(s.Db).Handle(Command(s, other.Id), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.True(await s.Db.Entries.AnyAsync(e => e.Id == other.Id));
    }
}
