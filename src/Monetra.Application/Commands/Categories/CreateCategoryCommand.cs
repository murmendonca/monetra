using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Categories;

public class CreateCategoryCommand : BaseCommand<CategoryResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    public string Name { get; set; } = string.Empty;
}
