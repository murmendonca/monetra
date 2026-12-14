using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>
/// Lançamento que se repete todo mês (aluguel, escola, salário...). Ao abrir um mês, vira um lançamento
/// pendente com os dados atuais do modelo. Alterar o modelo não muda meses já lançados.
/// </summary>
public class Recurrence : Entity<int>, IUserAudited
{
    public int WorkspaceId { get; private set; }
    public int GroupId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public int? DueDay { get; private set; }
    public string? Notes { get; private set; }

    /// <summary>Primeiro mês (dia 1) em que é lançada.</summary>
    public DateOnly StartMonth { get; private set; }

    /// <summary>Último mês (dia 1) em que é lançada; nulo = sem fim.</summary>
    public DateOnly? EndMonth { get; private set; }

    public Guid CreatedBy { get; private set; }

    /// <summary>Categoria opcional; os lançamentos gerados a partir daqui nascem com ela.</summary>
    public int? CategoryId { get; private set; }
    public Group? Group { get; private set; }

    /// <summary>Quem fez a última alteração (preenchido ao salvar).</summary>
    public Guid UpdatedBy { get; private set; }

    private Recurrence()
    { }

    public Recurrence(Group group, string description, decimal amount, int? dueDay, string? notes, DateOnly startMonth, Guid userId)
    {
        WorkspaceId = group.WorkspaceId;
        SetGroup(group);
        SetData(description, amount, dueDay, notes);
        StartMonth = EnsureFirstDay(startMonth);
        CreatedBy = userId;
    }

    public bool AppliesTo(DateOnly reference) =>
        reference >= StartMonth && (EndMonth is null || reference <= EndMonth);

    public void Update(Group group, string description, decimal amount, int? dueDay, string? notes)
    {
        SetGroup(group);
        SetData(description, amount, dueDay, notes);
    }

    /// <summary>Para de lançar depois do mês informado.</summary>
    public void EndAfter(DateOnly lastMonth)
    {
        lastMonth = EnsureFirstDay(lastMonth);
        if (lastMonth < StartMonth.AddMonths(-1))
            throw new DomainException("O mês final não pode ser anterior ao início.");

        EndMonth = lastMonth;
    }

    /// <summary>Muda só o dia de vencimento (ex.: trocado num mês, vale daqui em diante).</summary>
    public void SetDueDay(int? dueDay) => SetData(Description, Amount, dueDay, Notes);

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
        Amount = amount;
        DueDay = dueDay;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    internal static DateOnly EnsureFirstDay(DateOnly date) => new(date.Year, date.Month, 1);

    void IUserAudited.StampCreatedBy(Guid userId)
    {
        if (CreatedBy == Guid.Empty)
            CreatedBy = userId;
    }

    void IUserAudited.StampUpdatedBy(Guid userId) => UpdatedBy = userId;
}
