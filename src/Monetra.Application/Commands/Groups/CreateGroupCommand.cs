using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;
using Monetra.Domain.Enums;

namespace Monetra.Application.Commands.Groups;

/// <summary>Cria um grupo de lançamentos no fim da lista. O tipo (entrada ou despesa) não muda depois.</summary>
public class CreateGroupCommand : BaseCommand<GroupResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    public string Name { get; set; } = string.Empty;
    public EntryKind Kind { get; set; }
}
