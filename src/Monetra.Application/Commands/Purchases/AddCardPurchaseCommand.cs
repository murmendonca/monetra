using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Purchases;

/// <summary>
/// Lança uma compra na fatura. Com <see cref="Installments"/> &gt; 1, vira uma compra parcelada no cartão:
/// <see cref="Amount"/> é o valor de cada parcela e as próximas entram nas faturas dos meses seguintes.
/// </summary>
public class AddCardPurchaseCommand : BaseCommand<EntryResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int EntryId { get; set; }

    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateOnly? PurchaseDate { get; set; }
    public int Installments { get; set; } = 1;

    /// <summary>
    /// Compra parcelada já em andamento: a parcela que cai nesta fatura (ex.: 3 de 10). As anteriores ficam de fora;
    /// as seguintes entram nas faturas dos meses seguintes.
    /// </summary>
    public int CurrentInstallment { get; set; } = 1;

    /// <summary>Categoria opcional (nulo = sem categoria).</summary>
    public int? CategoryId { get; set; }

    /// <summary>
    /// Lançamento avulso do mesmo mês que esta compra substitui (era a mesma despesa lançada fora do cartão):
    /// é excluído junto, na mesma operação. Precisa estar em aberto (não pago) e não ser fixo, parcela nem fatura.
    /// </summary>
    public int? ReplacesEntryId { get; set; }
}
