using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Workspaces;

public class RenameWorkspaceCommandHandler(
    IWorkspaceAccessService accessService,
    IWorkspaceRepository workspaceRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RenameWorkspaceCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RenameWorkspaceCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Owner, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var workspace = await workspaceRepository.GetByIdAsync(command.WorkspaceId, ct);
        if (workspace is null)
            return Result.NotFound<bool>(WorkspaceAccessService.NotFoundMessage);

        workspace.Rename(command.Name);
        await unitOfWork.CommitAsync(ct);

        return Result.Success(true);
    }
}
