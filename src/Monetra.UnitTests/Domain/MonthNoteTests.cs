using System.Reflection;
using Monetra.Domain.Entities;
using Monetra.Domain.Exceptions;

namespace Monetra.UnitTests.Domain;

public class MonthNoteTests
{
    private static readonly Guid User = Guid.NewGuid();

    private static MonthNote Saved(MonthNote note, int id)
    {
        typeof(MonthNote).GetProperty(nameof(MonthNote.Id), BindingFlags.Public | BindingFlags.Instance)!.SetValue(note, id);
        return note;
    }

    [Fact(DisplayName = "Mês aceita várias anotações, com título opcional e texto aparado")]
    public void Month_HoldsManyNotes()
    {
        var month = MonthTests.NewMonth();

        month.AddNote("  Simulação carro ", "  Entrada de 20 mil  ", User);
        month.AddNote(null, "Ligar para o banco", User);

        Assert.Equal(2, month.Notes.Count);
        var first = month.Notes.First();
        Assert.Equal("Simulação carro", first.Title);
        Assert.Equal("Entrada de 20 mil", first.Content);
        Assert.Null(month.Notes.Last().Title);
    }

    [Fact(DisplayName = "Anotação vazia ou longa demais é recusada")]
    public void Note_ValidatesContent()
    {
        var month = MonthTests.NewMonth();

        Assert.Throws<DomainException>(() => month.AddNote("Título", "   ", User));
        Assert.Throws<DomainException>(() => month.AddNote(new string('t', MonthNote.TitleMaxLength + 1), "x", User));
        Assert.Throws<DomainException>(() => month.AddNote(null, new string('x', MonthNote.ContentMaxLength + 1), User));
    }

    [Fact(DisplayName = "Editar e excluir mexem só na anotação escolhida")]
    public void Note_UpdateAndRemove()
    {
        var month = MonthTests.NewMonth();
        Saved(month.AddNote(null, "Primeira", User), 1);
        Saved(month.AddNote(null, "Segunda", User), 2);

        month.UpdateNote(2, "Lembrete", "Segunda, editada", User);
        month.RemoveNote(1);

        var remaining = Assert.Single(month.Notes);
        Assert.Equal("Lembrete", remaining.Title);
        Assert.Equal("Segunda, editada", remaining.Content);
        Assert.Throws<DomainException>(() => month.RemoveNote(99));
    }

    [Fact(DisplayName = "Mês fechado não aceita anotações novas nem alterações")]
    public void ClosedMonth_BlocksNotes()
    {
        var month = MonthTests.NewMonth();
        Saved(month.AddNote(null, "Antes de fechar", User), 1);
        month.Close(DateTime.UtcNow);

        Assert.Throws<DomainException>(() => month.AddNote(null, "Depois", User));
        Assert.Throws<DomainException>(() => month.UpdateNote(1, null, "Outra", User));
        Assert.Throws<DomainException>(() => month.RemoveNote(1));
    }
}
