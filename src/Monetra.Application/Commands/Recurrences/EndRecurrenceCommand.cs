using System.Text.Json.Serialization;
using Monetra.Application.Common;

namespace Monetra.Application.Commands.Recurrences;

/// <summary>
/// Encerra a recorrência: o último mês lançado passa a ser o informado. Lançamentos não pagos
/// em meses abertos depois dele são removidos.
/// </summary>
public class EndRecurrenceCommand : BaseCommand<bool>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int RecurrenceId { get; set; }

    public int LastYear { get; set; }
    public int LastMonth { get; set; }
}
