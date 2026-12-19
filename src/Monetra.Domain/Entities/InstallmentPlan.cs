using Monetra.Domain.Exceptions;
using Monetra.Domain.Shared;

namespace Monetra.Domain.Entities;

/// <summary>
/// Compra, empréstimo ou imposto parcelado (ou um recebimento parcelado). Cada mês coberto recebe a parcela
/// correspondente como lançamento, exibida como "n/total".
/// </summary>
public class InstallmentPlan : Entity<int>, IUserAudited
{
    public const int MaxInstallments = 480;

    public int WorkspaceId { get; private set; }
    public int GroupId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal InstallmentAmount { get; private set; }

    /// <summary>
    /// Parcelas com valores diferentes: o valor de cada parcela, da 1 até a última (posição 0 = parcela 1).
    /// Nulo = todas valem <see cref="InstallmentAmount"/>.
    /// </summary>
    public decimal[]? InstallmentAmounts { get; private set; }

    public int TotalInstallments { get; private set; }

    /// <summary>Número da parcela que cai em <see cref="FirstMonth"/> (permite cadastrar algo já em andamento, ex.: 3/10).</summary>
    public int FirstInstallmentNumber { get; private set; }

    public DateOnly FirstMonth { get; private set; }
    public int? DueDay { get; private set; }
    public string? Notes { get; private set; }

    /// <summary>Preenchido quando o parcelamento é encerrado antes do fim (quitação antecipada).</summary>
    public DateOnly? EndedAfterMonth { get; private set; }

    /// <summary>Compra parcelada no cartão: as parcelas entram como compras nas faturas deste cartão.</summary>
    public int? CardId { get; private set; }

    public Guid CreatedBy { get; private set; }

    /// <summary>Categoria opcional; os lançamentos gerados a partir daqui nascem com ela.</summary>
    public int? CategoryId { get; private set; }
    public Group? Group { get; private set; }
    public Card? Card { get; private set; }

    /// <summary>Quem fez a última alteração (preenchido ao salvar).</summary>
    public Guid UpdatedBy { get; private set; }

    private InstallmentPlan()
    { }

    public InstallmentPlan(Group group, string description, decimal installmentAmount, int totalInstallments,
        int firstInstallmentNumber, DateOnly firstMonth, int? dueDay, string? notes, Guid userId)
    {
        if (totalInstallments is < 1 or > MaxInstallments)
            throw new DomainException($"O número de parcelas deve estar entre 1 e {MaxInstallments}.");

        if (firstInstallmentNumber < 1 || firstInstallmentNumber > totalInstallments)
            throw new DomainException("A parcela inicial deve estar entre 1 e o total de parcelas.");

        WorkspaceId = group.WorkspaceId;
        SetGroup(group);
        SetData(description, installmentAmount, dueDay, notes);
        TotalInstallments = totalInstallments;
        FirstInstallmentNumber = firstInstallmentNumber;
        FirstMonth = Recurrence.EnsureFirstDay(firstMonth);
        CreatedBy = userId;
    }

    /// <summary>
    /// Compra parcelada no cartão, começando na fatura do mês informado com a parcela <paramref name="firstInstallmentNumber"/>
    /// (1 para uma compra nova; 3 para uma que já estava na 3ª parcela).
    /// </summary>
    public static InstallmentPlan ForCard(Card card, string description, decimal installmentAmount, int totalInstallments,
        DateOnly firstMonth, Guid userId, int firstInstallmentNumber = 1)
    {
        var plan = new InstallmentPlan(card.Group ?? throw new DomainException("Grupo do cartão não carregado."),
            description, installmentAmount, totalInstallments, firstInstallmentNumber, firstMonth, card.DueDay, notes: null, userId)
        {
            Card = card,
            CardId = card.Id == 0 ? null : card.Id
        };
        return plan;
    }

    /// <summary>Último mês com parcela (considerando encerramento antecipado).</summary>
    public DateOnly LastMonth
    {
        get
        {
            var natural = FirstMonth.AddMonths(TotalInstallments - FirstInstallmentNumber);
            return EndedAfterMonth is { } ended && ended < natural ? ended : natural;
        }
    }

    public bool IsFinished(DateOnly currentMonth) => LastMonth < currentMonth;

    /// <summary>As parcelas têm valores diferentes (o valor de cada uma vem de <see cref="InstallmentAmounts"/>).</summary>
    public bool HasVariableAmounts => InstallmentAmounts is not null;

    /// <summary>Valor da parcela de número informado.</summary>
    public decimal AmountFor(int number) =>
        InstallmentAmounts is { } amounts && number >= 1 && number <= amounts.Length ? amounts[number - 1] : InstallmentAmount;

    /// <summary>
    /// Define o valor de cada parcela (uma posição por parcela, da 1 até o total). Nulo ou vazio volta a ter um valor só,
    /// o <see cref="InstallmentAmount"/>.
    /// </summary>
    public void SetAmounts(IReadOnlyList<decimal>? amounts)
    {
        if (amounts is null || amounts.Count == 0)
        {
            InstallmentAmounts = null;
            return;
        }

        if (amounts.Count != TotalInstallments)
            throw new DomainException($"Informe o valor das {TotalInstallments} parcelas.");

        foreach (var amount in amounts)
            EntryData.ValidateAmount(amount);

        InstallmentAmounts = amounts.ToArray();
    }

    /// <summary>Num parcelamento de valores diferentes, muda o valor de uma parcela (ex.: editada na tela do mês).</summary>
    public void SetAmountFor(int number, decimal amount)
    {
        if (InstallmentAmounts is null || number < 1 || number > InstallmentAmounts.Length)
            return;

        EntryData.ValidateAmount(amount);
        var amounts = InstallmentAmounts.ToArray();
        amounts[number - 1] = amount;
        InstallmentAmounts = amounts;
    }

    /// <summary>Num parcelamento de valores diferentes, dá o mesmo valor a esta parcela e às seguintes.</summary>
    public void SetAmountFrom(int number, decimal amount)
    {
        if (InstallmentAmounts is null)
            return;

        EntryData.ValidateAmount(amount);
        var amounts = InstallmentAmounts.ToArray();
        for (var i = Math.Max(number, 1) - 1; i < amounts.Length; i++)
            amounts[i] = amount;
        InstallmentAmounts = amounts;
    }

    /// <summary>Número da parcela que cai no mês informado, ou nulo se o mês não é coberto.</summary>
    public int? InstallmentNumberFor(DateOnly reference)
    {
        if (reference < FirstMonth || reference > LastMonth)
            return null;

        return FirstInstallmentNumber + MonthMath.MonthsBetween(FirstMonth, reference);
    }

    public void Update(Group group, string description, decimal installmentAmount, int? dueDay, string? notes)
    {
        SetGroup(group);
        SetData(description, installmentAmount, dueDay, notes);
    }

    /// <summary>
    /// Muda o total de parcelas (a primeira parcela e o mês dela não mudam, então a numeração continua a mesma).
    /// Não pode ficar abaixo de uma parcela já paga. Desfaz um encerramento antecipado: o fim passa a ser o do total novo.
    /// </summary>
    public void ChangeTotal(int totalInstallments, int highestPaidInstallment)
    {
        if (totalInstallments is < 1 or > MaxInstallments)
            throw new DomainException($"O número de parcelas deve estar entre 1 e {MaxInstallments}.");

        if (totalInstallments < FirstInstallmentNumber)
            throw new DomainException($"O parcelamento começa na parcela {FirstInstallmentNumber}: o total não pode ser menor que isso.");

        if (totalInstallments < highestPaidInstallment)
            throw new DomainException($"A parcela {highestPaidInstallment} já foi paga: o total não pode ser menor que {highestPaidInstallment}.");

        // Valores diferentes: as parcelas novas repetem o valor da última; as que saem levam o valor junto.
        if (InstallmentAmounts is { } amounts && amounts.Length != totalInstallments)
            InstallmentAmounts = Enumerable.Range(0, totalInstallments)
                .Select(i => i < amounts.Length ? amounts[i] : amounts[^1])
                .ToArray();

        TotalInstallments = totalInstallments;
        EndedAfterMonth = null;
    }

    /// <summary>Encerra o parcelamento: não gera parcelas depois do mês informado.</summary>
    public void EndAfter(DateOnly lastMonth)
    {
        lastMonth = Recurrence.EnsureFirstDay(lastMonth);
        if (lastMonth < FirstMonth.AddMonths(-1))
            throw new DomainException("O encerramento não pode ser anterior ao primeiro mês.");

        EndedAfterMonth = lastMonth;
    }

    /// <summary>Muda só o dia de vencimento (ex.: trocado num mês, vale daqui em diante).</summary>
    public void SetDueDay(int? dueDay) => SetData(Description, InstallmentAmount, dueDay, Notes);

    public void SetCategory(Category? category) => CategoryId = Category.Resolve(category, WorkspaceId, CategoryId);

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

    private void SetGroup(Group group)
    {
        if (group.WorkspaceId != WorkspaceId)
            throw new DomainException("Grupo inválido para este espaço.");

        if (!group.Active && group.Id != GroupId)
            throw new DomainException($"O grupo “{group.Name}” está desativado. Ative-o em Configurações › Grupos para usá-lo.");

        Group = group;
        GroupId = group.Id;
    }

    private void SetData(string description, decimal amount, int? dueDay, string? notes)
    {
        EntryData.Validate(description, amount, dueDay, notes);
        Description = description.Trim();
        InstallmentAmount = amount;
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
