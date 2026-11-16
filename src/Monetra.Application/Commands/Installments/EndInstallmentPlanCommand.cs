using System.Text.Json.Serialization;
using Monetra.Application.Common;

namespace Monetra.Application.Commands.Installments;

/// <summary>
/// Encerra o parcelamento antes do fim (quitação antecipada ou cancelamento): não lança parcelas depois do mês
/// informado e remove as parcelas não pagas dos meses abertos seguintes.
/// </summary>
public class EndInstallmentPlanCommand : BaseCommand<bool>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int PlanId { get; set; }

    public int LastYear { get; set; }
    public int LastMonth { get; set; }
}
