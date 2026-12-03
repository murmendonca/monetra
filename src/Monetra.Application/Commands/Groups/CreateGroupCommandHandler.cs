using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Groups;

public class CreateGroupCommandHandler(IWorkspaceAccessService accessService, IGroupRepository groupRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateGroupCommand, Result<GroupResponse>>
{
    public async Task<Result<GroupResponse>> Handle(CreateGroupCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<GroupResponse>(access);

        var existing = await groupRepository.ListByWorkspaceAsync(command.WorkspaceId, ct);
        var nextOrder = existing.Count == 0 ? 1 : existing.Max(g => g.SortOrder) + 1;

        var group = new Group(command.WorkspaceId, command.Name, command.Kind, nextOrder);
        await groupRepository.AddAsync(group, ct);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(GroupResponse.From(group));
    }
}
