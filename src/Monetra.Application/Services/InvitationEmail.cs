using System.Net;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;

namespace Monetra.Application.Services;

/// <summary>Monta o e-mail de convite.</summary>
public static class InvitationEmail
{
    public static EmailMessage Build(string to, string workspaceName, string inviterName, WorkspaceRole role, string link, DateTime expiresAt)
    {
        var roleText = role == WorkspaceRole.Editor ? "editar" : "visualizar";
        var expires = TimeZoneInfo.ConvertTimeFromUtc(expiresAt, Domain.Shared.BusinessCalendar.TimeZone).ToString("dd/MM/yyyy");
        var subject = $"{inviterName} convidou você para o espaço \"{workspaceName}\" no Monetra";

        static string e(string value) => WebUtility.HtmlEncode(value);
        var html = $"""
            <div style="font-family:Arial,sans-serif;max-width:480px;margin:auto;color:#0f172a">
              <h2 style="color:#0f766e">Monetra</h2>
              <p><strong>{e(inviterName)}</strong> convidou você para <strong>{roleText}</strong> as finanças do espaço <strong>{e(workspaceName)}</strong>.</p>
              <p style="margin:28px 0">
                <a href="{e(link)}" style="background:#0f766e;color:#fff;padding:12px 20px;border-radius:8px;text-decoration:none;font-weight:bold">Aceitar convite</a>
              </p>
              <p style="font-size:13px;color:#475569">O link vale até {expires}. Se você não esperava este convite, ignore este e-mail.</p>
              <p style="font-size:12px;color:#94a3b8">Se o botão não funcionar, copie e cole: {e(link)}</p>
            </div>
            """;

        var text = $"{inviterName} convidou você para {roleText} as finanças do espaço \"{workspaceName}\" no Monetra.\n\n" +
                   $"Aceite pelo link (válido até {expires}): {link}\n\nSe você não esperava este convite, ignore este e-mail.";

        return new EmailMessage(to, subject, html, text);
    }
}
