using Microsoft.Extensions.Logging;
using Monetra.Domain.Contracts.Services;

namespace Monetra.Infra.Email;

/// <summary>Sem provedor configurado: só registra no log (o link do convite também volta na resposta da API).</summary>
public class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        logger.LogWarning("E-mail não enviado (nenhum provedor configurado). Para: {To} · Assunto: {Subject}", message.To, message.Subject);
        return Task.CompletedTask;
    }
}
