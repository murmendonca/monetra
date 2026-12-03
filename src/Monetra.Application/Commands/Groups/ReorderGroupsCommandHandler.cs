using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Groups;

public class ReorderGroupsCommandHandler(IWorkspaceAccessService accessService, IGroupRepository groupRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<ReorderGroupsCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ReorderGroupsCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var groups = await groupRepository.ListTrackedByWorkspaceAsync(command.WorkspaceId, ct);
        if (groups.Count != command.GroupIds.Count || groups.Any(g => !command.GroupIds.Contains(g.Id)))
            return Result.Failure<bool>("A nova ordem precisa ter todos os grupos do espaço.");

        foreach (var group in groups)
            group.Update(group.Name, command.GroupIds.ToList().IndexOf(group.Id) + 1, group.Active);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
