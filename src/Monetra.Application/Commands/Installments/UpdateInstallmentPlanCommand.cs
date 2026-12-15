using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Installments;

/// <summary>
/// Altera os dados do parcelamento (vale para as próximas parcelas lançadas). Com <see cref="ApplyToPendingEntries"/>,
/// também atualiza as parcelas não pagas dos meses abertos a partir do mês atual
/// (ou de <see cref="FromYear"/>/<see cref="FromMonth"/>, quando informados).
/// </summary>
public class UpdateInstallmentPlanCommand : BaseCommand<InstallmentPlanResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int PlanId { get; set; }

    public int GroupId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal InstallmentAmount { get; set; }

    /// <summary>
    /// Valor de cada parcela, da 1 até o total (já com o total novo, se ele mudar). Nulo = não mexe nos valores;
    /// vazio = volta a ter um valor só. Num parcelamento de valores diferentes sem esta lista, "este e os próximos"
    /// (<see cref="FromYear"/>/<see cref="FromMonth"/>) dá o novo valor à parcela daquele mês e às seguintes.
    /// </summary>
    public List<decimal>? InstallmentAmounts { get; set; }
    public int? DueDay { get; set; }
    public string? Notes { get; set; }
    public bool ApplyToPendingEntries { get; set; }

    /// <summary>
    /// Novo total de parcelas (nulo = não muda). Aumentar lança as parcelas que faltam nos meses já abertos;
    /// diminuir tira as parcelas em aberto depois da nova última. Não pode ficar abaixo de uma parcela já paga.
    /// </summary>
    public int? TotalInstallments { get; set; }

    /// <summary>
    /// Mês a partir do qual <see cref="ApplyToPendingEntries"/> vale ("este e os próximos" na tela do mês).
    /// Sem ele, vale a partir do mês atual.
    /// </summary>
    public int? FromYear { get; set; }

    public int? FromMonth { get; set; }

    /// <summary>Categoria opcional (nulo = sem categoria).</summary>
    public int? CategoryId { get; set; }
}
