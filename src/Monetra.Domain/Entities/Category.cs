using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>
/// Categoria opcional de um lançamento ou compra: diz com o quê o dinheiro foi gasto (Mercado, Saúde, Lazer...).
/// É independente do grupo, que diz onde o lançamento aparece no mês (ex.: compra de farmácia no grupo
/// Cartões com categoria Saúde).
/// </summary>
public class Category : Entity<int>, IUserAudited
{
    public const int NameMaxLength = 60;

    /// <summary>Categorias com que todo espaço novo nasce (dá para renomear, desativar e criar outras).</summary>
    public static readonly IReadOnlyList<string> Defaults =
    [
        "Mercado", "Moradia", "Contas da casa", "Transporte", "Saúde", "Educação",
        "Restaurantes", "Lazer", "Compras", "Assinaturas", "Pets", "Outros"
    ];

    public int WorkspaceId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public bool Active { get; private set; } = true;

    /// <summary>Quem criou e quem fez a última alteração (preenchidos ao salvar; vazios em registros antigos).</summary>
    public Guid? CreatedBy { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    private Category()
    { }

    /// <summary>Categoria padrão de um espaço que ainda vai ser salvo (o id do espaço vem ao salvar).</summary>
    internal Category(Workspace workspace, string name)
    {
        WorkspaceId = workspace.Id;
        Name = ValidateName(name);
    }

    public Category(int workspaceId, string name)
    {
        WorkspaceId = workspaceId;
        Name = ValidateName(name);
    }

    public void Update(string name, bool active)
    {
        Name = ValidateName(name);
        Active = active;
    }

    /// <summary>
    /// Valida a categoria escolhida para algo do espaço e devolve o id a gravar (nulo = sem categoria).
    /// Uma categoria inativa só é aceita se já era a categoria atual (editar sem trocar não pode falhar).
    /// </summary>
    public static int? Resolve(Category? category, int workspaceId, int? currentCategoryId)
    {
        if (category is null)
            return null;

        if (category.WorkspaceId != workspaceId)
            throw new DomainException("Categoria inválida para este espaço.");

        if (!category.Active && category.Id != currentCategoryId)
            throw new DomainException("Esta categoria está inativa.");

        return category.Id;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome da categoria é obrigatório.");

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
            throw new DomainException($"O nome da categoria deve ter no máximo {NameMaxLength} caracteres.");

        return trimmed;
    }

    void IUserAudited.StampCreatedBy(Guid userId) => CreatedBy ??= userId;

    void IUserAudited.StampUpdatedBy(Guid userId) => UpdatedBy = userId;
}
