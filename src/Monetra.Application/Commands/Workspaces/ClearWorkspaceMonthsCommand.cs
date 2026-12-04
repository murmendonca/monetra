using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Workspaces;

/// <summary>Apaga todos os meses do espaço (lançamentos, compras de cartão e anotações). Grupos, categorias, cartões e pessoas ficam.</summary>
public class ClearWorkspaceMonthsCommand : BaseCommand<ClearWorkspaceMonthsResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    /// <summary>Também apaga os fixos e parcelamentos cadastrados (senão eles voltam a lançar nos meses que forem abertos).</summary>
    public bool IncludeTemplates { get; set; }
}
