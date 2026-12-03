using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Recurrences;

/// <summary>Cria uma recorrência e já a lança nos meses abertos a partir do mês inicial.</summary>
public class CreateRecurrenceCommand : BaseCommand<RecurrenceResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    public int GroupId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int? DueDay { get; set; }
    public string? Notes { get; set; }
    public int StartYear { get; set; }
    public int StartMonth { get; set; }

    /// <summary>Quantos meses lançar a partir do inicial (nulo = sem fim, até ser encerrada).</summary>
    public int? Months { get; set; }

    /// <summary>Categoria opcional (nulo = sem categoria).</summary>
    public int? CategoryId { get; set; }
}
