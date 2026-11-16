using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Cards;

public class ListCardsQuery : BaseQuery<IReadOnlyList<CardResponse>>
{
    public int WorkspaceId { get; init; }
}
