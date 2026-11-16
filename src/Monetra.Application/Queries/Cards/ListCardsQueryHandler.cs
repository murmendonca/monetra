using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Queries.Cards;

public class ListCardsQueryHandler(IWorkspaceAccessService accessService, ICardRepository cardRepository)
    : IRequestHandler<ListCardsQuery, Result<IReadOnlyList<CardResponse>>>
{
    public async Task<Result<IReadOnlyList<CardResponse>>> Handle(ListCardsQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<CardResponse>>(access);

        var cards = await cardRepository.ListByWorkspaceAsync(query.WorkspaceId, ct);
        return Result.Success<IReadOnlyList<CardResponse>>(cards.Select(CardResponse.From).ToList());
    }
}
