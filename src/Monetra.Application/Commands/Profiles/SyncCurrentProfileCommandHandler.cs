using MediatR;
using Monetra.Application.Responses;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Profiles;

public class SyncCurrentProfileCommandHandler(
    IProfileRepository profileRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMemberRepository memberRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork)
    : IRequestHandler<SyncCurrentProfileCommand, Result<MeResponse>>
{
    public async Task<Result<MeResponse>> Handle(SyncCurrentProfileCommand command, CancellationToken ct)
    {
        var userId = currentUser.UserId;

        var profile = await profileRepository.GetByIdAsync(userId, ct);
        if (profile is null)
        {
            profile = new Profile(userId, currentUser.Email, displayName: null);
            await profileRepository.AddAsync(profile, ct);
        }
        else
        {
            profile.SyncEmail(currentUser.Email);
        }

        if (!await memberRepository.UserHasAnyWorkspaceAsync(userId, ct))
            await workspaceRepository.AddAsync(new Workspace(Workspace.DefaultPersonalName, userId), ct);

        await unitOfWork.CommitAsync(ct);

        var workspaces = await workspaceRepository.ListForUserAsync(userId, ct);

        return Result.Success(new MeResponse(
            profile.Id,
            profile.Email,
            profile.DisplayName,
            workspaces.Select(WorkspaceResponse.From).ToList()));
    }
}
