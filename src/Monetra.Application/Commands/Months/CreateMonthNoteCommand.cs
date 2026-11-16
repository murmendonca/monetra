using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Months;

public class CreateMonthNoteCommand : BaseCommand<MonthNoteResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int MonthId { get; set; }

    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;
}
