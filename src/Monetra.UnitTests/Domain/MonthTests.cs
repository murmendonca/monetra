using System.Reflection;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.UnitTests.Domain;

public class MonthTests
{
    private static readonly Guid User = Guid.NewGuid();
    private const int WorkspaceId = 7;

    /// <summary>Grupo "salvo" (com Id e WorkspaceId), como viria do banco.</summary>
    internal static Group NewGroup(EntryKind kind = EntryKind.Expense, int id = 1, string name = "Fixos Família")
    {
        var group = new Group(WorkspaceId, name, kind, sortOrder: id * 10);
        typeof(Group).GetProperty(nameof(Group.Id), BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(group, id);
        return group;
    }

    internal static Month NewMonth(int year = 2026, int month = 11) => new(WorkspaceId, year, month);

    [Fact(DisplayName = "Espaço novo nasce com os grupos padrão da planilha")]
    public void Workspace_HasDefaultGroups()
    {
        var workspace = new Workspace("Casa", User);

        Assert.Equal(Group.Defaults.Count, workspace.Groups.Count);
        Assert.Contains(workspace.Groups, g => g is { Name: "Entradas", Kind: EntryKind.Income });
        Assert.Contains(workspace.Groups, g => g is { Name: "Cartões", Kind: EntryKind.Expense });
    }

    [Fact(DisplayName = "Mês guarda sempre o dia 1 como referência")]
    public void Month_ReferenceIsFirstDay()
    {
        var month = NewMonth(2026, 2);

        Assert.Equal(new DateOnly(2026, 2, 1), month.Reference);
        Assert.Equal(new DateOnly(2026, 1, 1), month.PreviousReference);
    }

    [Theory(DisplayName = "Mês inválido é rejeitado")]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(1999, 5)]
    public void Month_Invalid_Throws(int year, int month) =>
        Assert.Throws<DomainException>(() => new Month(WorkspaceId, year, month));

    [Fact(DisplayName = "Vencimento no dia 31 em fevereiro vira o último dia do mês")]
    public void DueDate_ClampsToLastDay()
    {
        Assert.Equal(new DateOnly(2026, 2, 28), NewMonth(2026, 2).DueDateFor(31));
        Assert.Equal(new DateOnly(2028, 2, 29), NewMonth(2028, 2).DueDateFor(31));
    }

    [Fact(DisplayName = "Status: pendente antes do vencimento, atrasado depois, pago quando pago")]
    public void Entry_Status()
    {
        var month = NewMonth(2026, 11);
        var entry = month.AddEntry(NewGroup(), "Luz", 220m, dueDay: 15, notes: null, User);

        Assert.Equal(EntryStatus.Pending, entry.StatusOn(new DateOnly(2026, 11, 15)));
        Assert.Equal(EntryStatus.Overdue, entry.StatusOn(new DateOnly(2026, 11, 16)));

        entry.MarkPaid(new DateOnly(2026, 11, 16), User);
        Assert.Equal(EntryStatus.Paid, entry.StatusOn(new DateOnly(2026, 12, 1)));

        entry.MarkUnpaid(User);
        Assert.Equal(EntryStatus.Overdue, entry.StatusOn(new DateOnly(2026, 11, 20)));
    }

    [Fact(DisplayName = "Lançamento sem vencimento nunca fica atrasado")]
    public void Entry_WithoutDueDay_IsNeverOverdue()
    {
        var entry = NewMonth().AddEntry(NewGroup(), "Mercado", 500m, dueDay: null, notes: null, User);

        Assert.Equal(EntryStatus.Pending, entry.StatusOn(new DateOnly(2030, 1, 1)));
    }

    [Theory(DisplayName = "Dados inválidos do lançamento são rejeitados")]
    [InlineData("", 10, null)]
    [InlineData("Luz", -1, null)]
    [InlineData("Luz", 10.123, null)]
    [InlineData("Luz", 10, 0)]
    [InlineData("Luz", 10, 32)]
    public void Entry_InvalidData_Throws(string description, double amount, int? dueDay) =>
        Assert.Throws<DomainException>(() =>
            NewMonth().AddEntry(NewGroup(), description, (decimal)amount, dueDay, notes: null, User));

    [Fact(DisplayName = "Grupo de outro espaço é rejeitado")]
    public void Entry_GroupFromOtherWorkspace_Throws()
    {
        var other = new Group(workspaceId: 99, "Outro", EntryKind.Expense, 10);

        Assert.Throws<DomainException>(() => NewMonth().AddEntry(other, "Luz", 10m, null, null, User));
    }

    [Fact(DisplayName = "Mês fechado não aceita alterações até ser reaberto")]
    public void ClosedMonth_BlocksChanges()
    {
        var month = NewMonth();
        var entry = month.AddEntry(NewGroup(), "Luz", 220m, 15, null, User);

        month.Close(DateTime.UtcNow);

        Assert.Throws<DomainException>(() => month.AddEntry(NewGroup(), "Água", 100m, 15, null, User));
        Assert.Throws<DomainException>(() => entry.MarkPaid(new DateOnly(2026, 11, 10), User));
        Assert.Throws<DomainException>(() => month.AddNote(null, "x", User));

        month.Reopen();
        entry.MarkPaid(new DateOnly(2026, 11, 10), User);
        Assert.True(entry.IsPaid);
    }

    [Fact(DisplayName = "Copiar do mês anterior traz os lançamentos como pendentes")]
    public void CopyEntries_ResetsPayment()
    {
        var october = NewMonth(2026, 10);
        var group = NewGroup();
        october.AddEntry(group, "Aluguel", 2200m, 10, "contrato", User).MarkPaid(new DateOnly(2026, 10, 9), User);
        october.AddEntry(group, "Internet", 100m, 10, null, User);

        var november = NewMonth(2026, 11);
        november.CopyEntriesFrom(october, User);

        Assert.Equal(2, november.Entries.Count);
        Assert.All(november.Entries, e => Assert.False(e.IsPaid));
        var rent = Assert.Single(november.Entries, e => e.Description == "Aluguel");
        Assert.Equal(2200m, rent.Amount);
        Assert.Equal(10, rent.DueDay);
        Assert.Equal("contrato", rent.Notes);
    }
}
