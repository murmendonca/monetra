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

        if (command.Kind is EntryKind kind && kind != group.Kind)
        {
            if (group.Kind == EntryKind.Income || kind == EntryKind.Income)
                return Result.Failure<GroupResponse>("Só dá para trocar entre despesa e reserva; um grupo de entradas continua de entradas.");
            if (group.Kind == EntryKind.Expense && kind == EntryKind.Reserve)
            {
                // Cartões precisam de um grupo de despesas, e sempre deve sobrar ao menos um.
                var groups = await groupRepository.ListTrackedByWorkspaceAsync(command.WorkspaceId, ct);
                if (!groups.Any(g => g.Id != group.Id && g.Kind == EntryKind.Expense))
                    return Result.Failure<GroupResponse>("Este é o único grupo de despesas: crie outro antes de transformá-lo em reserva.");
                if ((await groupRepository.CountUsageAsync(group.Id, ct)).Cards > 0)
                    return Result.Failure<GroupResponse>("Este grupo tem cartões: cartão só fica em grupo de despesas.");
            }

            group.ChangeKind(kind);
        }

        group.Update(command.Name, group.SortOrder, command.Active);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(GroupResponse.From(group));
    }
}
