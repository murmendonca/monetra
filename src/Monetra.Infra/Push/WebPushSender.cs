using System.Net;
using System.Text.Json;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Monetra.Domain.Contracts.Services;
using DeviceSubscription = Monetra.Domain.Entities.PushSubscription;

namespace Monetra.Infra.Push;

/// <summary>Envia notificações pelo protocolo Web Push (o mesmo para Chrome, Firefox, Edge e Safari/iPhone).</summary>
public class WebPushSender(HttpClient httpClient, IOptions<PushSettings> options, ILogger<WebPushSender> logger) : IPushSender
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly PushSettings _settings = options.Value;

    public string? PublicKey => _settings.Enabled ? _settings.PublicKey : null;

    public async Task<PushDelivery> SendAsync(DeviceSubscription subscription, PushNotification notification, CancellationToken ct = default)
    {
        if (!_settings.Enabled)
            return PushDelivery.Failed;

        var client = new PushServiceClient(httpClient)
        {
            DefaultAuthentication = new VapidAuthentication(_settings.PublicKey, _settings.PrivateKey) { Subject = _settings.Subject }
        };

        var target = new PushSubscription { Endpoint = subscription.Endpoint };
        target.SetKey(PushEncryptionKeyName.P256DH, subscription.P256dh);
        target.SetKey(PushEncryptionKeyName.Auth, subscription.Auth);

        var message = new PushMessage(JsonSerializer.Serialize(notification, Json))
        {
            Urgency = PushMessageUrgency.Normal,
            TimeToLive = (int)TimeSpan.FromHours(12).TotalSeconds
        };

        try
        {
            await client.RequestPushMessageDeliveryAsync(target, message, ct);
            return PushDelivery.Sent;
        }
        catch (PushServiceClientException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            return PushDelivery.Gone;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Falha ao enviar notificação para o aparelho {SubscriptionId}", subscription.Id);
            return PushDelivery.Failed;
        }
    }
}
