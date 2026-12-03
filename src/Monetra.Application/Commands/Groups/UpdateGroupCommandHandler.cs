using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Groups;

public class UpdateGroupCommandHandler(IWorkspaceAccessService accessService, IGroupRepository groupRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateGroupCommand, Result<GroupResponse>>
{
    public async Task<Result<GroupResponse>> Handle(UpdateGroupCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<GroupResponse>(access);

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.NotFound<GroupResponse>("Grupo não encontrado.");

        group.Update(command.Name, group.SortOrder, command.Active);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(GroupResponse.From(group));
    }
}
