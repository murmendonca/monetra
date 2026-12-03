using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>
/// Aparelho (navegador ou app instalado) que aceitou receber avisos de vencimento. Um usuário pode ter vários.
/// </summary>
public class PushSubscription : Entity<int>
{
    public const int EndpointMaxLength = 1000;
    public const int KeyMaxLength = 200;

    public Guid UserId { get; private set; }

    /// <summary>Endereço do serviço de push do navegador (único por aparelho).</summary>
    public string Endpoint { get; private set; } = string.Empty;

    public string P256dh { get; private set; } = string.Empty;
    public string Auth { get; private set; } = string.Empty;

    /// <summary>Último dia (fuso de São Paulo) em que este aparelho recebeu o aviso, para não repetir no mesmo dia.</summary>
    public DateOnly? LastNotifiedOn { get; private set; }

    private PushSubscription()
    { }

    public PushSubscription(Guid userId, string endpoint, string p256dh, string auth)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Usuário inválido.");

        UserId = userId;
        Update(userId, endpoint, p256dh, auth);
    }

    /// <summary>O navegador pode renovar as chaves, ou outra pessoa entrar no mesmo aparelho: o registro passa a ser dela.</summary>
    public void Update(Guid userId, string endpoint, string p256dh, string auth)
    {
        if (string.IsNullOrWhiteSpace(endpoint) || !Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new DomainException("Endereço de notificação inválido.");
        if (string.IsNullOrWhiteSpace(p256dh) || string.IsNullOrWhiteSpace(auth))
            throw new DomainException("Chaves de notificação inválidas.");

        UserId = userId;
        Endpoint = endpoint;
        P256dh = p256dh;
        Auth = auth;
    }

    public void MarkNotified(DateOnly day) => LastNotifiedOn = day;
}
