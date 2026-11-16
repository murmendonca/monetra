using System.Text.Json.Serialization;
using Monetra.Application.Common;

namespace Monetra.Application.Commands.Cards;

/// <summary>
/// Ativa ou desativa o cartão. Ao desativar, faturas vazias (sem valor, sem compras e não pagas) dos meses
/// abertos a partir do atual são removidas. Ao reativar, a fatura volta a ser criada nesses meses.
/// </summary>
public class SetCardActiveCommand : BaseCommand<bool>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int CardId { get; set; }

    public bool Active { get; set; }
}
