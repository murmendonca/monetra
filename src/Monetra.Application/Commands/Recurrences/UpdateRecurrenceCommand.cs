using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Recurrences;

/// <summary>
/// Altera o modelo da recorrência (vale para os próximos meses abertos). Com <see cref="ApplyToPendingEntries"/>,
/// também atualiza os lançamentos ainda não pagos dos meses abertos a partir do mês atual
/// (ou de <see cref="FromYear"/>/<see cref="FromMonth"/>, quando informados).
/// </summary>
public class UpdateRecurrenceCommand : BaseCommand<RecurrenceResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int RecurrenceId { get; set; }

    public int GroupId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int? DueDay { get; set; }
    public string? Notes { get; set; }
    public bool ApplyToPendingEntries { get; set; }

    /// <summary>
    /// Mês a partir do qual <see cref="ApplyToPendingEntries"/> vale ("este e os próximos" na tela do mês).
    /// Sem ele, vale a partir do mês atual.
    /// </summary>
    public int? FromYear { get; set; }

    public int? FromMonth { get; set; }

    /// <summary>Categoria opcional (nulo = sem categoria).</summary>
    public int? CategoryId { get; set; }
}
