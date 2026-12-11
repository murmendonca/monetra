using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>
/// Cartão de crédito. Em cada mês aberto vira uma fatura (lançamento do grupo do cartão) que pode ser
/// informada pelo total ou detalhada por compras.
/// </summary>
public class Card : Entity<int>, IUserAudited
{
    public const int NameMaxLength = 60;
    public const int HolderMaxLength = 60;

    public int WorkspaceId { get; private set; }
    public int GroupId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>Titular (ex.: "Eu", "Esposa", nome de um terceiro).</summary>
    public string? Holder { get; private set; }

    public int DueDay { get; private set; }

    /// <summary>Dia em que a fatura fecha (opcional). Compra depois dele cai na fatura do mês seguinte.</summary>
    public int? ClosingDay { get; private set; }

    /// <summary>Cartão de outra pessoa, usado por você (a despesa pode ser reembolsada).</summary>
    public bool IsThirdParty { get; private set; }

    public bool Active { get; private set; } = true;
    public Group? Group { get; private set; }

    /// <summary>Quem criou e quem fez a última alteração (preenchidos ao salvar; vazios em registros antigos).</summary>
    public Guid? CreatedBy { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    private Card()
    { }

    public Card(Group group, string name, string? holder, int dueDay, bool isThirdParty)
    {
        WorkspaceId = group.WorkspaceId;
        Set(group, name, holder, dueDay, isThirdParty);
    }

    public void Update(Group group, string name, string? holder, int dueDay, bool isThirdParty) =>
        Set(group, name, holder, dueDay, isThirdParty);

    /// <summary>
    /// Passa para outro grupo porque o grupo atual vai ser excluído. Vale também em mês fechado e já pago:
    /// só muda onde o item aparece, não os valores.
    /// </summary>
    public void MoveToGroup(Group group)
    {
        if (group.WorkspaceId != WorkspaceId || group.Kind != Enums.EntryKind.Expense)
            throw new DomainException("O grupo do cartão deve ser de despesas deste espaço.");

        Group = group;
        GroupId = group.Id;
    }

    public void SetActive(bool active) => Active = active;

    public void SetClosingDay(int? closingDay)
    {
        if (closingDay is < 1 or > 31)
            throw new DomainException("O dia de fechamento deve estar entre 1 e 31.");

        ClosingDay = closingDay;
    }

    private void Set(Group group, string name, string? holder, int dueDay, bool isThirdParty)
    {
        if (group.WorkspaceId != WorkspaceId)
            throw new DomainException("Grupo inválido para este espaço.");

        if (group.Kind != Enums.EntryKind.Expense)
            throw new DomainException("O grupo do cartão deve ser de despesas.");

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do cartão é obrigatório.");

        if (name.Trim().Length > NameMaxLength)
            throw new DomainException($"O nome do cartão deve ter no máximo {NameMaxLength} caracteres.");

        if (holder?.Trim().Length > HolderMaxLength)
            throw new DomainException($"O titular deve ter no máximo {HolderMaxLength} caracteres.");

        if (dueDay is < 1 or > 31)
            throw new DomainException("O dia de vencimento deve estar entre 1 e 31.");

        Group = group;
        GroupId = group.Id;
        Name = name.Trim();
        Holder = string.IsNullOrWhiteSpace(holder) ? null : holder.Trim();
        DueDay = dueDay;
        IsThirdParty = isThirdParty;
    }

    void IUserAudited.StampCreatedBy(Guid userId) => CreatedBy ??= userId;

    void IUserAudited.StampUpdatedBy(Guid userId) => UpdatedBy = userId;
}
