using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Installments;

/// <summary>
/// Cria um parcelamento e lança as parcelas nos meses já abertos. Para algo já em andamento, informe a parcela
/// que cai no primeiro mês (ex.: 3 de 10 em novembro).
/// </summary>
public class CreateInstallmentPlanCommand : BaseCommand<InstallmentPlanResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    public int GroupId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal InstallmentAmount { get; set; }
    public int TotalInstallments { get; set; }
    public int FirstInstallmentNumber { get; set; } = 1;
    public int FirstYear { get; set; }
    public int FirstMonth { get; set; }
    public int? DueDay { get; set; }
    public string? Notes { get; set; }

    /// <summary>Categoria opcional (nulo = sem categoria).</summary>
    public int? CategoryId { get; set; }
}
