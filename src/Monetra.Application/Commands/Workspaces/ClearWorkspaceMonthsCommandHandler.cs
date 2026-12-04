using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Workspaces;

public class ClearWorkspaceMonthsCommandHandler(
    IWorkspaceAccessService accessService,
    IMonthRepository monthRepository,
    IRecurrenceRepository recurrenceRepository,
    IInstallmentPlanRepository planRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ClearWorkspaceMonthsCommand, Result<ClearWorkspaceMonthsResponse>>
{
    public async Task<Result<ClearWorkspaceMonthsResponse>> Handle(ClearWorkspaceMonthsCommand command, CancellationToken ct)
    {
        // Só o dono: apaga o histórico de todo mundo que participa do espaço.
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Owner, ct);
        if (access.IsFailure)
            return Result.Failure<ClearWorkspaceMonthsResponse>(access);

        var months = await monthRepository.ListAllForRemovalAsync(command.WorkspaceId, ct);
        var entries = months.Sum(m => m.Entries.Count);
        foreach (var month in months)
            monthRepository.Remove(month);

        var recurrences = 0;
        var plans = 0;
        if (command.IncludeTemplates)
        {
            foreach (var recurrence in await recurrenceRepository.ListAllForRemovalAsync(command.WorkspaceId, ct))
            {
                recurrenceRepository.Remove(recurrence);
                recurrences++;
            }

            foreach (var plan in await planRepository.ListAllForRemovalAsync(command.WorkspaceId, ct))
            {
                planRepository.Remove(plan);
                plans++;
            }
        }

        // Tudo num único salvamento: ou apaga tudo, ou nada.
        await unitOfWork.CommitAsync(ct);
        return Result.Success(new ClearWorkspaceMonthsResponse(months.Count, entries, recurrences, plans));
    }
}
