using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Entries;

/// <summary>Marca o lançamento como pago (na data informada ou hoje) ou volta para pendente.</summary>
public class SetEntryPaidCommand : BaseCommand<EntryResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int EntryId { get; set; }

    public bool Paid { get; set; }
    public DateOnly? PaidOn { get; set; }
}
