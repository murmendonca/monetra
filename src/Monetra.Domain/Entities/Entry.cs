using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>Lançamento de um mês: uma entrada (receita) ou uma despesa.</summary>
public class Entry : Entity<int>, IUserAudited
{
    public const int DescriptionMaxLength = 120;
    public const int NotesMaxLength = 500;
    public const decimal MaxAmount = 999_999_999.99m;

    public int WorkspaceId { get; private set; }
    public int MonthId { get; private set; }
    public int GroupId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public int? DueDay { get; private set; }
    public DateOnly? PaidOn { get; private set; }
    public string? Notes { get; private set; }
    public int? RecurrenceId { get; private set; }
    public int? InstallmentPlanId { get; private set; }
    public int? InstallmentNumber { get; private set; }

    /// <summary>Fatura de cartão: o cartão a que pertence.</summary>
    public int? CardId { get; private set; }

    /// <summary>
    /// Fatura detalhada: total informado manualmente antes/além das compras. Serve para mostrar quanto
    /// ainda falta detalhar. Nulo quando não houve total manual.
    /// </summary>
    public decimal? DeclaredAmount { get; private set; }

    /// <summary>Categoria opcional (Mercado, Saúde...), independente do grupo.</summary>
    public int? CategoryId { get; private set; }

    public Guid CreatedBy { get; private set; }
    public Guid UpdatedBy { get; private set; }

    /// <summary>Quem marcou como pago (nulo em aberto ou em registros antigos).</summary>
    public Guid? PaidBy { get; private set; }

    public Month? Month { get; private set; }
    public Group? Group { get; private set; }
    public InstallmentPlan? InstallmentPlan { get; private set; }
    public Recurrence? Recurrence { get; private set; }
    public Card? Card { get; private set; }

    private readonly List<CardPurchase> _purchases = [];
    public IReadOnlyCollection<CardPurchase> Purchases => _purchases;

    private Entry()
    { }

    internal Entry(Month month, Group group, string description, decimal amount, int? dueDay, string? notes, Guid userId,
        bool allowInactiveGroup = false)
    {
        Month = month;
        WorkspaceId = month.WorkspaceId;
        MonthId = month.Id;
        SetGroup(group, allowInactiveGroup);
        SetData(description, amount, dueDay, notes);
        CreatedBy = UpdatedBy = userId;
    }

    public bool IsPaid => PaidOn is not null;
    public bool IsGenerated =>
        RecurrenceId is not null || InstallmentPlanId is not null || Recurrence is not null || InstallmentPlan is not null || IsCardBill;

    public bool IsCardBill => CardId is not null || Card is not null;
    public bool HasPurchases => _purchases.Count > 0;

    public void Update(Group group, string description, decimal amount, int? dueDay, string? notes, Guid userId)
    {
        EnsureMonthOpen();
        SetGroup(group);

        if (HasPurchases)
        {
            // Fatura detalhada: o total é a soma das compras; o valor digitado fica como total declarado.
            SetData(description, PurchasesTotal, dueDay, notes);
            DeclaredAmount = amount;
        }
        else
        {
            SetData(description, amount, dueDay, notes);
        }

        UpdatedBy = userId;
    }

    /// <summary>Muda só o dia de vencimento, mantendo o resto do lançamento.</summary>
    public void SetDueDay(int? dueDay, Guid userId)
    {
        EnsureMonthOpen();
        SetData(Description, Amount, dueDay, Notes);
        UpdatedBy = userId;
    }

    public void SetCategory(Category? category, Guid userId)
    {
        EnsureMonthOpen();
        CategoryId = Category.Resolve(category, WorkspaceId, CategoryId);
        UpdatedBy = userId;
    }

    /// <summary>
    /// Transforma este lançamento avulso na parcela <paramref name="currentNumber"/> de um parcelamento novo
    /// (ex.: "parcela 6/10" que veio da planilha). O parcelamento começa neste mês; os meses anteriores não mudam.
    /// </summary>
    public InstallmentPlan ConvertToInstallments(int currentNumber, int totalInstallments, Guid userId)
    {
        EnsureMonthOpen();
        EnsureStandalone();

        if (totalInstallments < 2)
            throw new DomainException("Um parcelamento precisa de pelo menos 2 parcelas.");

        var plan = new InstallmentPlan(Group ?? throw new DomainException("Grupo do lançamento não carregado."),
            Description, Amount, totalInstallments, currentNumber, Month!.Reference, DueDay, Notes, userId);
        LinkToInstallment(plan, currentNumber, userId);
        return plan;
    }

    /// <summary>
    /// Transforma este lançamento avulso num fixo novo que começa neste mês, com os mesmos dados. Os meses anteriores não mudam.
    /// </summary>
    public Recurrence ConvertToRecurrence(Guid userId)
    {
        EnsureMonthOpen();
        EnsureStandalone();

        var recurrence = new Recurrence(Group ?? throw new DomainException("Grupo do lançamento não carregado."),
            Description, Amount, DueDay, Notes, Month!.Reference, userId);
        LinkToRecurrence(recurrence, userId);
        return recurrence;
    }

    /// <summary>
    /// Liga um lançamento avulso a um fixo (o valor e os dados do lançamento ficam como estão). Um lançamento de outro fixo
    /// também pode passar para este, quando aquele fixo é absorvido por este.
    /// </summary>
    public void LinkToRecurrence(Recurrence recurrence, Guid userId)
    {
        EnsureMonthOpen();
        if (InstallmentPlanId is not null || InstallmentPlan is not null || IsCardBill)
            throw new DomainException("Este lançamento é uma parcela ou uma fatura de cartão.");

        if (recurrence.WorkspaceId != WorkspaceId)
            throw new DomainException("Fixo de outro espaço.");

        Recurrence = recurrence;
        RecurrenceId = recurrence.Id == 0 ? null : recurrence.Id;
        UpdatedBy = userId;
    }

    /// <summary>Liga um lançamento avulso a um parcelamento como a parcela informada (o valor e os dados do lançamento ficam como estão).</summary>
    public void LinkToInstallment(InstallmentPlan plan, int number, Guid userId)
    {
        EnsureMonthOpen();
        EnsureStandalone();

        if (plan.WorkspaceId != WorkspaceId)
            throw new DomainException("Parcelamento de outro espaço.");

        InstallmentPlan = plan;
        InstallmentPlanId = plan.Id == 0 ? null : plan.Id;
        InstallmentNumber = number;
        UpdatedBy = userId;
    }

    /// <summary>Desliga o lançamento do fixo: ele continua no mês como avulso.</summary>
    public void UnlinkFromRecurrence(Guid userId)
    {
        EnsureMonthOpen();
        Recurrence = null;
        RecurrenceId = null;
        UpdatedBy = userId;
    }

    private void EnsureStandalone()
    {
        if (IsGenerated)
            throw new DomainException("Este lançamento já é um fixo, uma parcela ou uma fatura de cartão.");
    }

    public decimal PurchasesTotal => _purchases.Sum(p => p.Amount);

    /// <summary>Quanto do total declarado ainda não foi detalhado em compras (nunca negativo).</summary>
    public decimal? UndetailedAmount =>
        HasPurchases && DeclaredAmount is decimal declared ? Math.Max(declared - PurchasesTotal, 0) : null;

    public CardPurchase AddPurchase(string description, decimal amount, DateOnly? purchaseDate, Guid userId)
    {
        EnsureCardBillOpen();
        var purchase = new CardPurchase(this, description, amount, purchaseDate, userId);
        AttachPurchase(purchase, userId);
        return purchase;
    }

    public void UpdatePurchase(CardPurchase purchase, string description, decimal amount, DateOnly? purchaseDate, Guid userId)
    {
        EnsureCardBillOpen();
        EnsureOwnPurchase(purchase);
        purchase.Update(description, amount, purchaseDate);
        RecalculateFromPurchases(userId);
    }

    public void SetPurchaseCategory(CardPurchase purchase, Category? category, Guid userId)
    {
        EnsureCardBillOpen();
        EnsureOwnPurchase(purchase);
        purchase.SetCategory(category);
        UpdatedBy = userId;
    }

    public void RemovePurchase(CardPurchase purchase, Guid userId)
    {
        EnsureCardBillOpen();
        EnsureOwnPurchase(purchase);
        _purchases.Remove(purchase);

        if (!HasPurchases)
        {
            // Voltou a ser fatura por total: usa o total declarado, se houver.
            Amount = DeclaredAmount ?? 0m;
            DeclaredAmount = null;
            UpdatedBy = userId;
        }
        else
        {
            RecalculateFromPurchases(userId);
        }
    }

    /// <summary>Adiciona a parcela de uma compra parcelada no cartão, se ainda não estiver na fatura.</summary>
    internal bool AddInstallmentPurchase(InstallmentPlan plan, int number, Guid userId)
    {
        if (_purchases.Any(p => (p.InstallmentPlanId == plan.Id && plan.Id != 0) || ReferenceEquals(p.InstallmentPlan, plan)))
            return false;

        AttachPurchase(CardPurchase.FromInstallment(this, plan, number, userId), userId);
        return true;
    }

    private void AttachPurchase(CardPurchase purchase, Guid userId)
    {
        // Primeira compra numa fatura que tinha total manual: guarda o total para mostrar o que falta detalhar.
        if (!HasPurchases && Amount > 0)
            DeclaredAmount = Amount;

        _purchases.Add(purchase);
        RecalculateFromPurchases(userId);
    }

    private void RecalculateFromPurchases(Guid userId)
    {
        var total = PurchasesTotal;
        if (total > MaxAmount)
            throw new DomainException("O total da fatura excede o limite.");

        Amount = total;
        UpdatedBy = userId;
    }

    private void EnsureCardBillOpen()
    {
        if (!IsCardBill)
            throw new DomainException("Compras só podem ser lançadas em faturas de cartão.");

        EnsureMonthOpen();
    }

    private void EnsureOwnPurchase(CardPurchase purchase)
    {
        if (!_purchases.Contains(purchase))
            throw new DomainException("A compra não pertence a esta fatura.");
    }

    public void MarkPaid(DateOnly paidOn, Guid userId)
    {
        EnsureMonthOpen();
        PaidOn = paidOn;
        PaidBy = userId;
        UpdatedBy = userId;
    }

    public void MarkUnpaid(Guid userId)
    {
        EnsureMonthOpen();
        PaidOn = null;
        PaidBy = null;
        UpdatedBy = userId;
    }

    /// <summary>
    /// Pago se tem data de pagamento; atrasado se o vencimento já passou (no fuso de São Paulo);
    /// caso contrário, pendente.
    /// </summary>
    public EntryStatus StatusOn(DateOnly today)
    {
        if (IsPaid)
            return EntryStatus.Paid;

        if (DueDay is int day && Month is not null && Month.DueDateFor(day) < today)
            return EntryStatus.Overdue;

        return EntryStatus.Pending;
    }

    internal static Entry FromRecurrence(Month month, Recurrence recurrence, Group group, Guid userId)
    {
        // A navegação garante o vínculo mesmo quando a recorrência acabou de ser criada (Id ainda 0).
        return new Entry(month, group, recurrence.Description, recurrence.Amount, recurrence.DueDay, recurrence.Notes, userId)
        {
            Recurrence = recurrence,
            RecurrenceId = recurrence.Id == 0 ? null : recurrence.Id,
            CategoryId = recurrence.CategoryId
        };
    }

    internal static Entry FromInstallment(Month month, InstallmentPlan plan, Group group, int number, Guid userId)
    {
        return new Entry(month, group, plan.Description, plan.AmountFor(number), plan.DueDay, plan.Notes, userId)
        {
            InstallmentPlan = plan,
            InstallmentPlanId = plan.Id == 0 ? null : plan.Id,
            InstallmentNumber = number,
            CategoryId = plan.CategoryId
        };
    }

    internal static Entry FromCard(Month month, Card card, Guid userId) =>
        new(month, card.Group ?? throw new DomainException("Grupo do cartão não carregado."),
            card.Name, 0m, card.DueDay, notes: null, userId)
        {
            Card = card,
            CardId = card.Id == 0 ? null : card.Id
        };

    internal Entry CopyTo(Month target, Guid userId) =>
        new(target, Group ?? throw new DomainException("Grupo do lançamento não carregado."),
            Description, Amount, DueDay, Notes, userId)
        {
            CategoryId = CategoryId
        };

    internal void EnsureMonthOpen()
    {
        if (Month is null)
            throw new DomainException("Mês do lançamento não carregado.");

        Month.EnsureOpen();
    }

    /// <summary>
    /// Passa para outro grupo porque o grupo atual vai ser excluído. Vale também em mês fechado e já pago:
    /// só muda onde o item aparece, não os valores.
    /// </summary>
    public void MoveToGroup(Group group)
    {
        if (group.WorkspaceId != WorkspaceId)
            throw new DomainException("Grupo inválido para este espaço.");

        Group = group;
        GroupId = group.Id;
    }

    private void SetGroup(Group group, bool allowInactive = false)
    {
        if (group.WorkspaceId != WorkspaceId)
            throw new DomainException("Grupo inválido para este espaço.");

        // Grupo desativado continua valendo para o que já está nele (editar sem trocar de grupo não pode falhar).
        if (!group.Active && !allowInactive && group.Id != GroupId)
            throw new DomainException($"O grupo “{group.Name}” está desativado. Ative-o em Configurações › Grupos para usá-lo.");

        Group = group;
        GroupId = group.Id;
    }

    private void SetData(string description, decimal amount, int? dueDay, string? notes)
    {
        EntryData.Validate(description, amount, dueDay, notes);
        Description = description.Trim();
        Amount = amount;
        DueDay = dueDay;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    void IUserAudited.StampCreatedBy(Guid userId)
    {
        if (CreatedBy == Guid.Empty)
            CreatedBy = userId;
    }

    void IUserAudited.StampUpdatedBy(Guid userId) => UpdatedBy = userId;
}
