namespace Monetra.Infra.Push;

/// <summary>
/// Seção "Push": par de chaves VAPID (base64url) que identifica o Monetra para os serviços de push dos navegadores.
/// Sem as chaves os avisos ficam desligados. Em desenvolvimento a API gera um par local sozinha.
/// </summary>
public class PushSettings
{
    public const string Section = "Push";

    public string? PublicKey { get; set; }
    public string? PrivateKey { get; set; }

    /// <summary>Contato exigido pelos serviços de push (mailto: ou URL do site).</summary>
    public string Subject { get; set; } = "mailto:nao-responda@monetra.local";

    public bool Enabled => !string.IsNullOrWhiteSpace(PublicKey) && !string.IsNullOrWhiteSpace(PrivateKey);
}
