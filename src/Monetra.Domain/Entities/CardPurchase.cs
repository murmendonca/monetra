using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>Compra lançada dentro de uma fatura de cartão (detalhamento da fatura).</summary>
public class CardPurchase : Entity<int>, IUserAudited
{
    public int WorkspaceId { get; private set; }
    public int EntryId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public DateOnly? PurchaseDate { get; private set; }
    public int? InstallmentPlanId { get; private set; }
    public int? InstallmentNumber { get; private set; }
    public Guid CreatedBy { get; private set; }

    /// <summary>Categoria opcional da compra (Mercado, Saúde...).</summary>
    public int? CategoryId { get; private set; }

    public Entry? Entry { get; private set; }
    public InstallmentPlan? InstallmentPlan { get; private set; }

    /// <summary>Quem fez a última alteração (preenchido ao salvar).</summary>
    public Guid UpdatedBy { get; private set; }

    private CardPurchase()
    { }

    internal CardPurchase(Entry bill, string description, decimal amount, DateOnly? purchaseDate, Guid userId)
    {
        Entry = bill;
        EntryId = bill.Id;
        WorkspaceId = bill.WorkspaceId;
        Set(description, amount, purchaseDate);
        CreatedBy = userId;
    }

    internal static CardPurchase FromInstallment(Entry bill, InstallmentPlan plan, int number, Guid userId) =>
        new(bill, plan.Description, plan.InstallmentAmount, purchaseDate: null, userId)
        {
            InstallmentPlan = plan,
            InstallmentPlanId = plan.Id == 0 ? null : plan.Id,
            InstallmentNumber = number,
            CategoryId = plan.CategoryId
        };

    internal void Update(string description, decimal amount, DateOnly? purchaseDate) => Set(description, amount, purchaseDate);

    internal void SetCategory(Category? category) => CategoryId = Category.Resolve(category, WorkspaceId, CategoryId);

    private void Set(string description, decimal amount, DateOnly? purchaseDate)
    {
        EntryData.Validate(description, amount, dueDay: null, notes: null);
        if (amount == 0)
            throw new DomainException("O valor da compra deve ser maior que zero.");

        Description = description.Trim();
        Amount = amount;
        PurchaseDate = purchaseDate;
    }

    void IUserAudited.StampCreatedBy(Guid userId)
    {
        if (CreatedBy == Guid.Empty)
            CreatedBy = userId;
    }

    void IUserAudited.StampUpdatedBy(Guid userId) => UpdatedBy = userId;
}
