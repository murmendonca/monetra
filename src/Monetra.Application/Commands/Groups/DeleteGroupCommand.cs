using System.Text.Json.Serialization;
using Monetra.Application.Common;

namespace Monetra.Application.Commands.Groups;

/// <summary>
/// Exclui o grupo. Se houver lançamentos (de qualquer mês), fixos, parcelamentos ou cartões nele,
/// <see cref="MoveToGroupId"/> diz para qual grupo do mesmo tipo eles vão antes.
/// </summary>
public class DeleteGroupCommand : BaseCommand<bool>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int GroupId { get; set; }

    public int? MoveToGroupId { get; set; }
}
