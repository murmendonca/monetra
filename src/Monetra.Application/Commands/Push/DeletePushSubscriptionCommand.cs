using Monetra.Application.Common;

namespace Monetra.Application.Commands.Push;

/// <summary>Desliga os avisos neste aparelho.</summary>
public class DeletePushSubscriptionCommand : BaseCommand<bool>
{
    public string Endpoint { get; set; } = string.Empty;
}
