using System.Reflection;
using Monetra.Domain.Entities;
using Monetra.Domain.Exceptions;

namespace Monetra.UnitTests.Domain;

public class CategoryTests
{
    private static readonly Guid User = Guid.NewGuid();

    private static Category NewCategory(int id = 7, string name = "Saúde", int? workspaceId = null)
    {
        var category = new Category(workspaceId ?? MonthTests.NewMonth().WorkspaceId, name);
        typeof(Category).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)!.SetValue(category, id);
        return category;
    }

    [Fact(DisplayName = "Lançamento recebe e perde a categoria")]
    public void Entry_SetsAndClearsCategory()
    {
        var entry = MonthTests.NewMonth().AddEntry(MonthTests.NewGroup(), "Farmácia", 89.9m, 16, null, User);

        entry.SetCategory(NewCategory(), User);
        Assert.Equal(7, entry.CategoryId);

        entry.SetCategory(null, User);
        Assert.Null(entry.CategoryId);
    }

    [Fact(DisplayName = "Categoria de outro espaço é recusada")]
    public void Entry_RejectsOtherWorkspaceCategory()
    {
        var entry = MonthTests.NewMonth().AddEntry(MonthTests.NewGroup(), "Farmácia", 89.9m, 16, null, User);

        Assert.Throws<DomainException>(() => entry.SetCategory(NewCategory(workspaceId: 999), User));
    }

    [Fact(DisplayName = "Categoria inativa só vale se já era a atual")]
    public void InactiveCategory_OnlyIfAlreadySet()
    {
        var month = MonthTests.NewMonth();
        var category = NewCategory();
        var withCategory = month.AddEntry(MonthTests.NewGroup(), "Farmácia", 89.9m, 16, null, User);
        withCategory.SetCategory(category, User);
        category.Update(category.Name, active: false);

        withCategory.SetCategory(category, User);
        Assert.Equal(7, withCategory.CategoryId);

        var other = month.AddEntry(MonthTests.NewGroup(), "Dentista", 200m, 20, null, User);
        Assert.Throws<DomainException>(() => other.SetCategory(category, User));
    }

    [Fact(DisplayName = "Lançamento gerado por um fixo nasce com a categoria do fixo")]
    public void RecurrenceEntry_InheritsCategory()
    {
        var month = MonthTests.NewMonth();
        var recurrence = new Recurrence(MonthTests.NewGroup(), "Plano de saúde", 650m, 10, null, month.Reference, User);
        recurrence.SetCategory(NewCategory());

        month.ApplyRecurrence(recurrence, User);

        Assert.Equal(7, Assert.Single(month.Entries).CategoryId);
    }

    [Fact(DisplayName = "Parcela gerada nasce com a categoria do parcelamento")]
    public void InstallmentEntry_InheritsCategory()
    {
        var month = MonthTests.NewMonth();
        var plan = new InstallmentPlan(MonthTests.NewGroup(), "Óculos", 120m, 5, 1, month.Reference, 10, null, User);
        plan.SetCategory(NewCategory());

        month.ApplyInstallment(plan, User);

        Assert.Equal(7, Assert.Single(month.Entries).CategoryId);
    }
}
