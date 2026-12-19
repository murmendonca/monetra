using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Groups;

public class DeleteGroupCommandHandler(IWorkspaceAccessService accessService, IGroupRepository groupRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteGroupCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteGroupCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var groups = await groupRepository.ListTrackedByWorkspaceAsync(command.WorkspaceId, ct);
        var group = groups.FirstOrDefault(g => g.Id == command.GroupId);
        if (group is null)
            return Result.NotFound<bool>("Grupo não encontrado.");

        // Reserva é opcional; entradas e despesas precisam de ao menos um grupo cada.
        if (group.Kind != EntryKind.Reserve && !groups.Any(g => g.Id != group.Id && g.Kind == group.Kind))
            return Result.Failure<bool>(group.Kind == EntryKind.Income
                ? "Este é o único grupo de entradas: crie outro antes de excluí-lo."
                : "Este é o único grupo de despesas: crie outro antes de excluí-lo.");

        var usage = await groupRepository.CountUsageAsync(group.Id, ct);
        if (!usage.IsEmpty)
        {
            var target = groups.FirstOrDefault(g => g.Id == command.MoveToGroupId);
            if (target is null || target.Id == group.Id)
                return Result.Failure<bool>($"O grupo “{group.Name}” tem lançamentos: escolha para qual grupo eles vão.");
            if (target.Kind != group.Kind)
                return Result.Failure<bool>("Escolha um grupo do mesmo tipo (entrada, despesa ou reserva).");
            if (!target.Active)
                return Result.Failure<bool>($"O grupo “{target.Name}” está desativado: escolha um grupo ativo.");

            await groupRepository.MoveContentsAsync(group.Id, target, ct);
        }

        groupRepository.Remove(group);
        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
