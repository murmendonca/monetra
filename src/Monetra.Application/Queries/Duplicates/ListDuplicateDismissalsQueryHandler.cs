using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Queries.Duplicates;

public class ListDuplicateDismissalsQueryHandler(IWorkspaceAccessService accessService, IDuplicateDismissalRepository repository)
    : IRequestHandler<ListDuplicateDismissalsQuery, Result<IReadOnlyList<DuplicateDismissalResponse>>>
{
    public async Task<Result<IReadOnlyList<DuplicateDismissalResponse>>> Handle(ListDuplicateDismissalsQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<DuplicateDismissalResponse>>(access);

        var list = await repository.ListByWorkspaceAsync(query.WorkspaceId, ct);
        return Result.Success<IReadOnlyList<DuplicateDismissalResponse>>(list.Select(DuplicateDismissalResponse.From).ToList());
    }
}
