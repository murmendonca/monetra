using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>
/// "Não é repetido": um par de nomes que o site marcaria como possível lançamento repetido, mas que a pessoa
/// já disse que são coisas diferentes (ex.: duas contas de "Luz" de casas diferentes). Vale para todos os meses.
/// A chave vem pronta do site: os dois nomes normalizados (sem acento, maiúscula e "parcela x/y"), em ordem, unidos por "|".
/// </summary>
public class DuplicateDismissal : Entity<int>, IUserAudited
{
    public const int KeyMaxLength = 300;

    public int WorkspaceId { get; private set; }
    public string Key { get; private set; } = string.Empty;

    public Guid? CreatedBy { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    private DuplicateDismissal()
    { }

    public DuplicateDismissal(int workspaceId, string key)
    {
        WorkspaceId = workspaceId;
        Key = ValidateKey(key);
    }

    public static string ValidateKey(string key)
    {
        var trimmed = key?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || !trimmed.Contains('|'))
            throw new DomainException("Par de lançamentos inválido.");
        if (trimmed.Length > KeyMaxLength)
            throw new DomainException($"O par de lançamentos deve ter no máximo {KeyMaxLength} caracteres.");
        return trimmed;
    }

    void IUserAudited.StampCreatedBy(Guid userId) => CreatedBy ??= userId;

    void IUserAudited.StampUpdatedBy(Guid userId) => UpdatedBy = userId;
}
