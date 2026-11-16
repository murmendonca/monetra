namespace Monetra.Domain.Entities;

/// <summary>
/// Perfil do usuário na aplicação. O Id é o mesmo do usuário no Supabase Auth (claim "sub").
/// </summary>
public class Profile : Entity<Guid>
{
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;

    private Profile()
    { }

    public Profile(Guid userId, string email, string? displayName)
    {
        if (userId == Guid.Empty)
            throw new Exceptions.DomainException("Usuário inválido.");

        Id = userId;
        Email = NormalizeEmail(email);
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? DefaultDisplayName(Email) : displayName.Trim();
    }

    public bool SyncEmail(string email)
    {
        var normalized = NormalizeEmail(email);
        if (normalized == Email)
            return false;

        Email = normalized;
        return true;
    }

    public void Rename(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            throw new Exceptions.DomainException("O nome de exibição é obrigatório.");

        DisplayName = displayName.Trim();
    }

    private static string NormalizeEmail(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    private static string DefaultDisplayName(string email)
    {
        var at = email.IndexOf('@');
        return at > 0 ? email[..at] : "Usuário";
    }
}
