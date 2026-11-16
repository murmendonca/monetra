using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Invitations;

public class CreateInvitationCommandHandler(
    IWorkspaceAccessService accessService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMemberRepository memberRepository,
    IInvitationRepository invitationRepository,
    IInvitationTokenService tokenService,
    IInvitationSender invitationSender,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<CreateInvitationCommand, Result<InvitationLinkResponse>>
{
    public async Task<Result<InvitationLinkResponse>> Handle(CreateInvitationCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Owner, ct);
        if (access.IsFailure)
            return Result.Failure<InvitationLinkResponse>(access);

        var email = command.Email.Trim().ToLowerInvariant();
        if (await memberRepository.IsEmailMemberAsync(command.WorkspaceId, email, ct))
            return Result.Failure<InvitationLinkResponse>("Esta pessoa já participa do espaço.");

        var workspace = await workspaceRepository.GetByIdAsync(command.WorkspaceId, ct);
        if (workspace is null)
            return Result.NotFound<InvitationLinkResponse>(WorkspaceAccessService.NotFoundMessage);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var (token, hash) = tokenService.Create();

        var invitation = await invitationRepository.FindOpenByEmailAsync(command.WorkspaceId, email, ct);
        if (invitation is null)
        {
            invitation = new Invitation(command.WorkspaceId, email, command.Role, hash, currentUser.UserId, now);
            await invitationRepository.AddAsync(invitation, ct);
        }
        else
        {
            invitation.Renew(hash, command.Role, now);
        }

        await unitOfWork.CommitAsync(ct);
        return Result.Success(await invitationSender.SendAsync(invitation, token, workspace.Name, ct));
    }
}
