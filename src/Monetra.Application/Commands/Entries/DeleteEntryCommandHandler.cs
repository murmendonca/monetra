using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Entries;

public class DeleteEntryCommandHandler(
    IWorkspaceAccessService accessService,
    IEntryRepository entryRepository,
    IRecurrenceRepository recurrenceRepository,
    IMonthRepository monthRepository,
    IMonthEntryGenerator entryGenerator,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteEntryCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteEntryCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var entry = await entryRepository.FindAsync(command.WorkspaceId, command.EntryId, ct);
        if (entry is null)
            return Result.NotFound<bool>("Lançamento não encontrado.");

        entry.Month!.EnsureOpen();

        if (command.IncludeFollowing && !entry.IsCardBill)
            foreach (var following in await FollowingAsync(entry, ct))
                entryRepository.Remove(following);

        entryRepository.Remove(entry);
        await unitOfWork.CommitAsync(ct);

        return Result.Success(true);
    }

    /// <summary>O que sai junto com o lançamento: os pendentes dos meses abertos seguintes.</summary>
    private async Task<IReadOnlyList<Entry>> FollowingAsync(Entry entry, CancellationToken ct)
    {
        var reference = entry.Month!.Reference;

        if (entry.RecurrenceId is int recurrenceId &&
            await recurrenceRepository.FindAsync(entry.WorkspaceId, recurrenceId, ct) is { } recurrence)
        {
            recurrence.EndAfter(reference.AddMonths(-1));
            return await entryGenerator.PendingEntriesAsync(recurrence, reference.AddMonths(1), ct);
        }

        if (entry.InstallmentPlan is { } plan)
        {
            plan.EndAfter(reference.AddMonths(-1));
            return await entryGenerator.PendingEntriesAsync(plan, reference.AddMonths(1), ct);
        }

        var months = await monthRepository.ListOpenFromAsync(entry.WorkspaceId, reference.AddMonths(1), ct);
        return FollowingCopies.Find(months, reference, entry.GroupId, entry.Description, entry.Id).ToList();
    }
}
