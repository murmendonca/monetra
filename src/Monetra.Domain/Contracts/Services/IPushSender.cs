using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Services;

/// <summary>Notificação curta mostrada pelo sistema do aparelho. Url é a página aberta ao tocar.</summary>
public record PushNotification(string Title, string Body, string Url, string Tag);

public enum PushDelivery
{
    Sent,

    /// <summary>O aparelho cancelou a inscrição (app desinstalado, permissão revogada): pode apagar o registro.</summary>
    Gone,

    Failed
}

public interface IPushSender
{
    /// <summary>Chave pública VAPID que o navegador usa para se inscrever; nula quando o envio não está configurado.</summary>
    string? PublicKey { get; }

    Task<PushDelivery> SendAsync(PushSubscription subscription, PushNotification notification, CancellationToken ct = default);
}
