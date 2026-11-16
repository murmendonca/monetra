using System.Text.Json.Serialization;
using Monetra.Application.Common;

namespace Monetra.Application.Commands.Months;

public class UpdateMonthNotesCommand : BaseCommand<bool>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int MonthId { get; set; }

    public string? Notes { get; set; }
}
