using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Categories;

public class ListCategoriesQuery : BaseQuery<IReadOnlyList<CategoryResponse>>
{
    public int WorkspaceId { get; init; }
}
