using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Purchases;

/// <summary>Remove uma compra desta fatura (em compra parcelada, só a parcela deste mês).</summary>
public class DeleteCardPurchaseCommand : BaseCommand<EntryResponse>
{
    public int WorkspaceId { get; init; }
    public int EntryId { get; init; }
    public int PurchaseId { get; init; }
}
