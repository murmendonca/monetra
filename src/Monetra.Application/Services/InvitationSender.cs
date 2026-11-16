using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Monetra.Application.Common;
using Monetra.Application.Responses;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;

namespace Monetra.Application.Services;

public class InvitationSender(
    IEmailSender emailSender,
    IProfileRepository profileRepository,
    ICurrentUserService currentUser,
    IOptions<AppSettings> settings,
    ILogger<InvitationSender> logger) : IInvitationSender
{
    public async Task<InvitationLinkResponse> SendAsync(Invitation invitation, string token, string workspaceName, CancellationToken ct = default)
    {
        var link = $"{settings.Value.BaseUrl.TrimEnd('/')}/convite/{token}";
        var inviter = await profileRepository.GetByIdAsync(currentUser.UserId, ct);
        var message = InvitationEmail.Build(invitation.Email, workspaceName, inviter?.DisplayName ?? "Alguém",
            invitation.Role, link, invitation.ExpiresAt);

        var sent = true;
        try
        {
            await emailSender.SendAsync(message, ct);
        }
        catch (Exception ex)
        {
            // O convite continua válido: o dono pode copiar o link e enviar por outro meio.
            sent = false;
            logger.LogWarning(ex, "Falha ao enviar e-mail do convite {InvitationId}", invitation.Id);
        }

        return new InvitationLinkResponse(invitation.Id, invitation.Email, invitation.Role, invitation.ExpiresAt, link, sent);
    }
}
