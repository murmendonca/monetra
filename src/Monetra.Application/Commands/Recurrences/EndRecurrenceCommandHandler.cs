using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Recurrences;

public class EndRecurrenceCommandHandler(
    IWorkspaceAccessService accessService,
    IRecurrenceRepository recurrenceRepository,
    IEntryRepository entryRepository,
    IMonthEntryGenerator entryGenerator,
    IUnitOfWork unitOfWork)
    : IRequestHandler<EndRecurrenceCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(EndRecurrenceCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var recurrence = await recurrenceRepository.FindAsync(command.WorkspaceId, command.RecurrenceId, ct);
        if (recurrence is null)
            return Result.NotFound<bool>("Recorrência não encontrada.");

        var lastMonth = MonthMath.FirstDay(command.LastYear, command.LastMonth);
        recurrence.EndAfter(lastMonth);

        foreach (var entry in await entryGenerator.PendingEntriesAsync(recurrence, lastMonth.AddMonths(1), ct))
            entryRepository.Remove(entry);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
