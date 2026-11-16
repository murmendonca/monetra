using System.Text.Json.Serialization;
using Monetra.Application.Common;

namespace Monetra.Application.Commands.Months;

public class UpdateMonthNoteCommand : BaseCommand<bool>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int MonthId { get; set; }

    [JsonIgnore]
    public int NoteId { get; set; }

    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;
}
