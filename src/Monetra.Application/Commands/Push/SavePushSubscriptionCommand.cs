using Monetra.Application.Common;

namespace Monetra.Application.Commands.Push;

/// <summary>Liga os avisos neste aparelho (dados que o navegador devolve em pushManager.subscribe).</summary>
public class SavePushSubscriptionCommand : BaseCommand<bool>
{
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
}
