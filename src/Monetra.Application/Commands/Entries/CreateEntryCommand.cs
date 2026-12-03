using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Entries;

public class CreateEntryCommand : BaseCommand<EntryResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int MonthId { get; set; }

    public int GroupId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int? DueDay { get; set; }
    public string? Notes { get; set; }
    public bool Paid { get; set; }

    /// <summary>Categoria opcional (nulo = sem categoria).</summary>
    public int? CategoryId { get; set; }
}
