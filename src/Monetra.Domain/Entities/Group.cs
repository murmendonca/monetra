using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>
/// Agrupador dos lançamentos (equivale aos blocos da planilha: Entradas, Fixos Família, Cartões...).
/// Todo espaço nasce com os grupos padrão; o usuário pode criar, renomear, desativar e excluir.
/// </summary>
public class Group : Entity<int>, IUserAudited
{
    public const int NameMaxLength = 60;

    public static readonly IReadOnlyList<(string Name, EntryKind Kind)> Defaults =
    [
        ("Entradas", EntryKind.Income),
        ("Contas de casa", EntryKind.Expense),
        ("Alimentação", EntryKind.Expense),
        ("Cartões", EntryKind.Expense),
        ("Lançamentos variáveis", EntryKind.Expense)
    ];

    public int WorkspaceId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public EntryKind Kind { get; private set; }
    public int SortOrder { get; private set; }
    public bool Active { get; private set; } = true;

    /// <summary>Quem criou e quem fez a última alteração (preenchidos ao salvar; vazios em registros antigos).</summary>
    public Guid? CreatedBy { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    private Group()
    { }

    internal Group(Workspace workspace, string name, EntryKind kind, int sortOrder)
    {
        Workspace = workspace;
        Name = ValidateName(name);
        Kind = kind;
        SortOrder = sortOrder;
    }

    public Group(int workspaceId, string name, EntryKind kind, int sortOrder)
    {
        WorkspaceId = workspaceId;
        Name = ValidateName(name);
        Kind = kind;
        SortOrder = sortOrder;
    }

    public Workspace? Workspace { get; private set; }

    /// <summary>
    /// Troca entre despesa e reserva (um grupo criado como despesa para guardar dinheiro vira reserva, e vice-versa).
    /// Entradas não mudam de tipo: o sinal dos lançamentos inverteria.
    /// </summary>
    public void ChangeKind(EntryKind kind)
    {
        if (kind == Kind)
            return;
        if (Kind == EntryKind.Income || kind == EntryKind.Income)
            throw new DomainException("Só dá para trocar entre despesa e reserva; um grupo de entradas continua de entradas.");
        Kind = kind;
    }

    public void Update(string name, int sortOrder, bool active)
    {
        Name = ValidateName(name);
        SortOrder = sortOrder;
        Active = active;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do grupo é obrigatório.");

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
            throw new DomainException($"O nome do grupo deve ter no máximo {NameMaxLength} caracteres.");

        return trimmed;
    }

    void IUserAudited.StampCreatedBy(Guid userId) => CreatedBy ??= userId;

    void IUserAudited.StampUpdatedBy(Guid userId) => UpdatedBy = userId;
}
