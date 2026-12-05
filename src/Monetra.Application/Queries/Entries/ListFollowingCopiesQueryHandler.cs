using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Queries.Entries;

public class ListFollowingCopiesQueryHandler(
    IWorkspaceAccessService accessService,
    IEntryRepository entryRepository,
    IMonthRepository monthRepository)
    : IRequestHandler<ListFollowingCopiesQuery, Result<IReadOnlyList<FollowingCopyResponse>>>
{
    public async Task<Result<IReadOnlyList<FollowingCopyResponse>>> Handle(ListFollowingCopiesQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<FollowingCopyResponse>>(access);

        var entry = await entryRepository.FindAsync(query.WorkspaceId, query.EntryId, ct);
        if (entry is null)
            return Result.NotFound<IReadOnlyList<FollowingCopyResponse>>("Lançamento não encontrado.");

        if (entry.IsGenerated)
            return Result.Success<IReadOnlyList<FollowingCopyResponse>>([]);

        var reference = entry.Month!.Reference;
        var months = await monthRepository.ListOpenFromAsync(query.WorkspaceId, reference.AddMonths(1), ct);

        return Result.Success<IReadOnlyList<FollowingCopyResponse>>(
            FollowingCopies.Find(months, reference, entry.GroupId, entry.Description, entry.Id)
                .Select(e => new FollowingCopyResponse(e.Id, e.Month!.Reference.Year, e.Month.Reference.Month, e.Amount))
                .ToList());
    }
}
