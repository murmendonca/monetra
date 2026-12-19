using System.Reflection;
using Monetra.Application.Responses;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.UnitTests.Domain;

public class CardTests
{
    private static readonly Guid User = Guid.NewGuid();
    private static DateOnly M(int year, int month) => new(year, month, 1);

    private static T WithId<T>(T entity, int id)
    {
        typeof(T).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)!.SetValue(entity, id);
        return entity;
    }

    private static Card NewCard(int id = 1, string name = "Cartão A", int dueDay = 8) =>
        WithId(new Card(MonthTests.NewGroup(EntryKind.Expense, id: 4, name: "Cartões"), name, "Eu", dueDay, isThirdParty: false), id);

    [Fact(DisplayName = "Abrir mês cria uma fatura zerada por cartão ativo, sem duplicar")]
    public void Month_CreatesOneBillPerCard()
    {
        var month = MonthTests.NewMonth(2026, 11);
        var card = NewCard();

        Assert.True(month.ApplyCard(card, User));
        Assert.False(month.ApplyCard(card, User));

        var bill = Assert.Single(month.Entries);
        Assert.Equal("Cartão A", bill.Description);
        Assert.Equal(0m, bill.Amount);
        Assert.Equal(8, bill.DueDay);
        Assert.True(bill.IsCardBill);
    }

    [Fact(DisplayName = "Cartão inativo não gera fatura")]
    public void InactiveCard_NoBill()
    {
        var card = NewCard();
        card.SetActive(false);

        Assert.False(MonthTests.NewMonth().ApplyCard(card, User));
    }

    [Fact(DisplayName = "Cartão só pode usar grupo de despesas")]
    public void Card_RequiresExpenseGroup() =>
        Assert.Throws<DomainException>(() =>
            new Card(MonthTests.NewGroup(EntryKind.Income, id: 1, name: "Entradas"), "X", null, 10, false));

    [Fact(DisplayName = "Fatura por total: o valor informado é o total")]
    public void Bill_TotalMode()
    {
        var month = MonthTests.NewMonth();
        month.ApplyCard(NewCard(), User);
        var bill = month.Entries.Single();

        bill.Update(bill.Group!, bill.Description, 1500m, 8, null, User);

        Assert.Equal(1500m, bill.Amount);
        Assert.False(bill.HasPurchases);
        Assert.Null(bill.UndetailedAmount);
    }

    [Fact(DisplayName = "Detalhar fatura: total vira a soma das compras e mostra o que falta detalhar")]
    public void Bill_DetailedMode()
    {
        var month = MonthTests.NewMonth();
        month.ApplyCard(NewCard(), User);
        var bill = month.Entries.Single();
        bill.Update(bill.Group!, bill.Description, 1500m, 8, null, User);

        bill.AddPurchase("Mercado", 400m, new DateOnly(2026, 10, 20), User);
        var pharmacy = bill.AddPurchase("Farmácia", 100m, null, User);

        Assert.Equal(500m, bill.Amount);
        Assert.Equal(1500m, bill.DeclaredAmount);
        Assert.Equal(1000m, bill.UndetailedAmount);

        bill.UpdatePurchase(pharmacy, "Farmácia", 150m, null, User);
        Assert.Equal(550m, bill.Amount);

        // Editar o "valor" de uma fatura detalhada ajusta o total declarado, não a soma.
        bill.Update(bill.Group!, bill.Description, 2000m, 8, null, User);
        Assert.Equal(550m, bill.Amount);
        Assert.Equal(1450m, bill.UndetailedAmount);
    }

    [Fact(DisplayName = "Remover todas as compras volta ao total declarado")]
    public void Bill_RemoveAllPurchases_RestoresDeclared()
    {
        var month = MonthTests.NewMonth();
        month.ApplyCard(NewCard(), User);
        var bill = month.Entries.Single();
        bill.Update(bill.Group!, bill.Description, 900m, 8, null, User);
        var purchase = bill.AddPurchase("Mercado", 300m, null, User);

        bill.RemovePurchase(purchase, User);

        Assert.Equal(900m, bill.Amount);
        Assert.Null(bill.DeclaredAmount);
        Assert.False(bill.HasPurchases);
    }

    [Fact(DisplayName = "Compra não pode ser lançada em lançamento que não é fatura, nem com valor zero")]
    public void Purchase_Rules()
    {
        var month = MonthTests.NewMonth();
        var entry = month.AddEntry(MonthTests.NewGroup(), "Luz", 100m, 10, null, User);
        Assert.Throws<DomainException>(() => entry.AddPurchase("X", 10m, null, User));

        month.ApplyCard(NewCard(), User);
        var bill = month.Entries.Single(e => e.IsCardBill);
        Assert.Throws<DomainException>(() => bill.AddPurchase("X", 0m, null, User));
    }

    [Fact(DisplayName = "Compra parcelada no cartão entra como compra n/total na fatura de cada mês")]
    public void CardInstallment_GoesIntoBills()
    {
        var card = NewCard();
        var plan = WithId(InstallmentPlan.ForCard(card, "TV", 250m, 4, M(2026, 11), User), 9);

        var december = MonthTests.NewMonth(2026, 12);
        Assert.True(december.ApplyInstallment(plan, User));     // cria a fatura se ainda não existe
        Assert.False(december.ApplyInstallment(plan, User));    // não duplica

        var bill = Assert.Single(december.Entries);
        Assert.True(bill.IsCardBill);
        var purchase = Assert.Single(bill.Purchases);
        Assert.Equal(2, purchase.InstallmentNumber);
        Assert.Equal(250m, bill.Amount);

        Assert.False(MonthTests.NewMonth(2027, 3).ApplyInstallment(plan, User)); // depois da 4ª parcela
    }

    [Fact(DisplayName = "Compra parcelada já em andamento começa na parcela informada e termina no total")]
    public void CardInstallment_StartsMidway()
    {
        var plan = WithId(InstallmentPlan.ForCard(NewCard(), "Notebook", 300m, 10, M(2026, 12), User, firstInstallmentNumber: 8), 9);

        var december = MonthTests.NewMonth(2026, 12);
        Assert.True(december.ApplyInstallment(plan, User));
        Assert.Equal(8, Assert.Single(Assert.Single(december.Entries).Purchases).InstallmentNumber);

        Assert.Equal(M(2027, 2), plan.LastMonth);                                // 8, 9 e 10
        Assert.False(MonthTests.NewMonth(2027, 3).ApplyInstallment(plan, User));
    }

    [Fact(DisplayName = "Copiar do mês anterior não copia faturas")]
    public void Copy_SkipsBills()
    {
        var november = MonthTests.NewMonth(2026, 11);
        november.ApplyCard(NewCard(), User);
        november.AddEntry(MonthTests.NewGroup(), "Avulso", 10m, null, null, User);

        var december = MonthTests.NewMonth(2026, 12);
        december.CopyEntriesFrom(november, User);

        Assert.Equal("Avulso", Assert.Single(december.Entries).Description);
    }

    [Fact(DisplayName = "Resposta da fatura traz as compras e o valor não detalhado")]
    public void Response_IncludesPurchases()
    {
        var month = MonthTests.NewMonth(2026, 11);
        month.ApplyCard(NewCard(), User);
        var bill = month.Entries.Single();
        bill.Update(bill.Group!, bill.Description, 300m, 8, null, User);
        bill.AddPurchase("Mercado", 100m, new DateOnly(2026, 10, 30), User);

        var response = EntryResponse.From(bill, new DateOnly(2026, 11, 1));

        Assert.Equal(100m, response.Amount);
        Assert.Equal(200m, response.UndetailedAmount);
        Assert.Equal("Mercado", Assert.Single(response.Purchases).Description);
    }

    [Fact(DisplayName = "Dia de fechamento é opcional e precisa estar entre 1 e 31")]
    public void ClosingDay_Validated()
    {
        var card = new Card(MonthTests.NewGroup(EntryKind.Expense, id: 4, name: "Cartões"), "Nubank", "Eu", 10, isThirdParty: false);

        card.SetClosingDay(3);
        Assert.Equal(3, card.ClosingDay);

        card.SetClosingDay(null);
        Assert.Null(card.ClosingDay);

        Assert.Throws<DomainException>(() => card.SetClosingDay(32));
    }
}
