using System.Text.Json.Serialization;
using Monetra.Application.Common;

namespace Monetra.Application.Commands.Groups;

/// <summary>Define a ordem dos grupos (a mesma da tela do mês). A lista deve trazer todos os grupos do espaço.</summary>
public class ReorderGroupsCommand : BaseCommand<bool>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    public IReadOnlyList<int> GroupIds { get; set; } = [];
}
