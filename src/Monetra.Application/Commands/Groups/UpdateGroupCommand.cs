using Monetra.Domain.Enums;
using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Groups;

/// <summary>
/// Renomeia, ativa ou desativa o grupo. Desativar só o tira das opções de novos lançamentos:
/// os lançamentos, fixos e parcelamentos que já usam o grupo continuam nele.
/// </summary>
public class UpdateGroupCommand : BaseCommand<GroupResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int GroupId { get; set; }

    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; } = true;

    /// <summary>Novo tipo, só entre despesa e reserva (nulo = mantém).</summary>
    public EntryKind? Kind { get; set; }
}
