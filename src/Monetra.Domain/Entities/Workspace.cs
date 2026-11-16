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

    public string Name { get; private set; } = string.Empty;
    public Guid OwnerId { get; private set; }
    public IReadOnlyCollection<WorkspaceMember> Members => _members;

    private Workspace()
    { }

    public Workspace(string name, Guid ownerId)
    {
        if (ownerId == Guid.Empty)
            throw new DomainException("Dono do espaço inválido.");

        Name = ValidateName(name);
        OwnerId = ownerId;
        _members.Add(new WorkspaceMember(this, ownerId, WorkspaceRole.Owner));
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
