using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>
/// Espaço financeiro (ex.: "Casa"). Todos os dados financeiros pertencem a um espaço,
/// que pode ser compartilhado com outras pessoas.
/// </summary>
public class Workspace : Entity<int>
{
    public const int NameMaxLength = 80;
    public const string DefaultPersonalName = "Pessoal";

    private readonly List<WorkspaceMember> _members = [];
    private readonly List<Group> _groups = [];
    private readonly List<Category> _categories = [];

    public string Name { get; private set; } = string.Empty;
    public Guid OwnerId { get; private set; }
    public IReadOnlyCollection<WorkspaceMember> Members => _members;
    public IReadOnlyCollection<Group> Groups => _groups;
    public IReadOnlyCollection<Category> Categories => _categories;

    private Workspace()
    { }

    public Workspace(string name, Guid ownerId)
    {
        if (ownerId == Guid.Empty)
            throw new DomainException("Dono do espaço inválido.");

        Name = ValidateName(name);
        OwnerId = ownerId;
        _members.Add(new WorkspaceMember(this, ownerId, WorkspaceRole.Owner));

        for (var i = 0; i < Group.Defaults.Count; i++)
            _groups.Add(new Group(this, Group.Defaults[i].Name, Group.Defaults[i].Kind, sortOrder: (i + 1) * 10));

        foreach (var category in Category.Defaults)
            _categories.Add(new Category(this, category));
    }

    public void Rename(string name) => Name = ValidateName(name);

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do espaço é obrigatório.");

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
            throw new DomainException($"O nome do espaço deve ter no máximo {NameMaxLength} caracteres.");

        return trimmed;
    }
}
