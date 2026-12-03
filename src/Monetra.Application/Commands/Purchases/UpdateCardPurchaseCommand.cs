using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Purchases;

/// <summary>Altera uma compra desta fatura (em compra parcelada, só a parcela deste mês).</summary>
public class UpdateCardPurchaseCommand : BaseCommand<EntryResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int EntryId { get; set; }

    [JsonIgnore]
    public int PurchaseId { get; set; }

    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateOnly? PurchaseDate { get; set; }

    /// <summary>Categoria opcional (nulo = sem categoria).</summary>
    public int? CategoryId { get; set; }
}
