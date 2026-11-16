using MediatR;
using Monetra.Application.Responses;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Workspaces;

public class CreateWorkspaceCommandHandler(
    IWorkspaceRepository workspaceRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateWorkspaceCommand, Result<WorkspaceResponse>>
{
    public async Task<Result<WorkspaceResponse>> Handle(CreateWorkspaceCommand command, CancellationToken ct)
    {
        var workspace = new Workspace(command.Name, currentUser.UserId);
        await workspaceRepository.AddAsync(workspace, ct);
        await unitOfWork.CommitAsync(ct);

        return Result.Success(new WorkspaceResponse(workspace.Id, workspace.Name, WorkspaceRole.Owner, MemberCount: 1));
    }
}
