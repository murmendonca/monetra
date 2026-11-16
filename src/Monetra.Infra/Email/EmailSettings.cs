namespace Monetra.Infra.Email;

/// <summary>
/// Seção "Email". Prioridade: Resend (se houver ApiKey) → SMTP (se houver Host) → só log (desenvolvimento sem e-mail).
/// </summary>
public class EmailSettings
{
    public const string Section = "Email";

    /// <summary>Remetente, ex.: "Monetra &lt;convites@seu-dominio.com&gt;" (domínio verificado no Resend).</summary>
    public string From { get; set; } = "Monetra <nao-responda@monetra.local>";

    public ResendSettings Resend { get; set; } = new();
    public SmtpSettings Smtp { get; set; } = new();

    public class ResendSettings
    {
        public string? ApiKey { get; set; }
    }

    public class SmtpSettings
    {
        public string? Host { get; set; }
        public int Port { get; set; } = 25;
        public string? User { get; set; }
        public string? Password { get; set; }
        public bool UseSsl { get; set; }
    }
}
