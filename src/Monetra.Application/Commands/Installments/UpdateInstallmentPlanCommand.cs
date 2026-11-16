using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Installments;

/// <summary>
/// Altera os dados do parcelamento (vale para as próximas parcelas lançadas). Com <see cref="ApplyToPendingEntries"/>,
/// também atualiza as parcelas não pagas dos meses abertos a partir do mês atual.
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
    public int? DueDay { get; set; }
    public string? Notes { get; set; }
    public bool ApplyToPendingEntries { get; set; }
}
