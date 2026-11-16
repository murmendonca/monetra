using MediatR;
using Monetra.Application.Commands.Invitations;
using Monetra.Application.Responses;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Models;

namespace Monetra.Application.Queries.Invitations;

public class GetInvitationPreviewQueryHandler(
    IInvitationRepository invitationRepository,
    IProfileRepository profileRepository,
    IInvitationTokenService tokenService,
    TimeProvider timeProvider)
    : IRequestHandler<GetInvitationPreviewQuery, Result<InvitationPreviewResponse>>
{
    public async Task<Result<InvitationPreviewResponse>> Handle(GetInvitationPreviewQuery query, CancellationToken ct)
    {
        var invitation = await invitationRepository.FindByTokenHashAsync(tokenService.Hash(query.Token), ct);
        if (invitation is null)
            return Result.NotFound<InvitationPreviewResponse>(AcceptInvitationCommandHandler.InvalidMessage);

        var inviter = await profileRepository.GetByIdAsync(invitation.InvitedBy, ct);
        return Result.Success(new InvitationPreviewResponse(
            invitation.Workspace!.Name,
            inviter?.DisplayName ?? "Alguém",
            invitation.Email,
            invitation.Role,
            invitation.ExpiresAt,
            invitation.IsPending(timeProvider.GetUtcNow().UtcDateTime)));
    }
}
