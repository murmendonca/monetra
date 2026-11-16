using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Invitations;

public class ResendInvitationCommandHandler(
    IWorkspaceAccessService accessService,
    IInvitationRepository invitationRepository,
    IInvitationTokenService tokenService,
    IInvitationSender invitationSender,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<ResendInvitationCommand, Result<InvitationLinkResponse>>
{
    public async Task<Result<InvitationLinkResponse>> Handle(ResendInvitationCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Owner, ct);
        if (access.IsFailure)
            return Result.Failure<InvitationLinkResponse>(access);

        var invitation = await invitationRepository.FindAsync(command.WorkspaceId, command.InvitationId, ct);
        if (invitation is null || invitation.AcceptedAt is not null)
            return Result.NotFound<InvitationLinkResponse>("Convite não encontrado.");

        var (token, hash) = tokenService.Create();
        invitation.Renew(hash, invitation.Role, timeProvider.GetUtcNow().UtcDateTime);
        await unitOfWork.CommitAsync(ct);

        return Result.Success(await invitationSender.SendAsync(invitation, token, invitation.Workspace!.Name, ct));
    }
}
