using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Categories;

/// <summary>Renomeia, ativa ou desativa. Desativada some das opções, mas continua no que já foi lançado.</summary>
public class UpdateCategoryCommand : BaseCommand<CategoryResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
}
