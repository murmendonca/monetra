using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Queries.Categories;

public class ListCategoriesQueryHandler(IWorkspaceAccessService accessService, ICategoryRepository categoryRepository)
    : IRequestHandler<ListCategoriesQuery, Result<IReadOnlyList<CategoryResponse>>>
{
    public async Task<Result<IReadOnlyList<CategoryResponse>>> Handle(ListCategoriesQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<CategoryResponse>>(access);

        var categories = await categoryRepository.ListByWorkspaceAsync(query.WorkspaceId, ct);
        return Result.Success<IReadOnlyList<CategoryResponse>>(categories.Select(CategoryResponse.From).ToList());
    }
}
