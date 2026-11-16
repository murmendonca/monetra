using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using Monetra.Domain.Contracts.Services;

namespace Monetra.Infra.Email;

/// <summary>Envio pela API HTTP do Resend (https://resend.com/docs/api-reference/emails/send-email).</summary>
public class ResendEmailSender(HttpClient httpClient, IOptions<EmailSettings> settings) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
        {
            Content = JsonContent.Create(new
            {
                from = settings.Value.From,
                to = new[] { message.To },
                subject = message.Subject,
                html = message.Html,
                text = message.Text
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.Value.Resend.ApiKey);

        using var response = await httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Resend respondeu {(int)response.StatusCode}: {body}");
        }
    }
}
