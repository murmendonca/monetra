using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>
/// Convite para participar de um espaço. Só o hash do token é persistido;
/// o token em texto puro vai apenas no link enviado por e-mail.
/// </summary>
public class Invitation : Entity<int>
{
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(7);

    public int WorkspaceId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public WorkspaceRole Role { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public DateTime? AcceptedAt { get; private set; }
    public Guid? AcceptedBy { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public Guid InvitedBy { get; private set; }
    public Workspace? Workspace { get; private set; }

    private Invitation()
    { }

    public Invitation(int workspaceId, string email, WorkspaceRole role, string tokenHash, Guid invitedBy, DateTime utcNow)
    {
        if (role == WorkspaceRole.Owner)
            throw new DomainException("Convites só podem ser de editor ou leitor.");

        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("O e-mail do convidado é obrigatório.");

        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new DomainException("Token do convite inválido.");

        WorkspaceId = workspaceId;
        Email = email.Trim().ToLowerInvariant();
        Role = role;
        TokenHash = tokenHash;
        InvitedBy = invitedBy;
        ExpiresAt = utcNow.Add(DefaultLifetime);
    }

    public bool IsPending(DateTime utcNow) => AcceptedAt is null && RevokedAt is null && ExpiresAt > utcNow;

    public void Accept(Guid userId, DateTime utcNow)
    {
        if (!IsPending(utcNow))
            throw new DomainException("Este convite não está mais disponível.");

        AcceptedAt = utcNow;
        AcceptedBy = userId;
    }

    /// <summary>Gera um novo link (novo token e nova validade), invalidando o anterior.</summary>
    public void Renew(string tokenHash, WorkspaceRole role, DateTime utcNow)
    {
        if (AcceptedAt is not null)
            throw new DomainException("Este convite já foi aceito.");

        if (role == WorkspaceRole.Owner)
            throw new DomainException("Convites só podem ser de editor ou leitor.");

        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new DomainException("Token do convite inválido.");

        TokenHash = tokenHash;
        Role = role;
        ExpiresAt = utcNow.Add(DefaultLifetime);
        RevokedAt = null;
    }

    public void Revoke(DateTime utcNow)
    {
        if (AcceptedAt is not null)
            throw new DomainException("Este convite já foi aceito.");

        RevokedAt ??= utcNow;
    }
}
