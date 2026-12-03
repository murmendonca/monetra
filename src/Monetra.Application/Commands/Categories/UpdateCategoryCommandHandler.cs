using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Categories;

public class UpdateCategoryCommandHandler(IWorkspaceAccessService accessService, ICategoryRepository categoryRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateCategoryCommand, Result<CategoryResponse>>
{
    public async Task<Result<CategoryResponse>> Handle(UpdateCategoryCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<CategoryResponse>(access);

        var category = await categoryRepository.FindAsync(command.WorkspaceId, command.CategoryId, ct);
        if (category is null)
            return Result.NotFound<CategoryResponse>(CategoryLookup.NotFound);

        category.Update(command.Name, command.Active);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(CategoryResponse.From(category));
    }
}
