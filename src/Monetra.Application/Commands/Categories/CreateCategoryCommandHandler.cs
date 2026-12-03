using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Categories;

public class CreateCategoryCommandHandler(IWorkspaceAccessService accessService, ICategoryRepository categoryRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateCategoryCommand, Result<CategoryResponse>>
{
    public async Task<Result<CategoryResponse>> Handle(CreateCategoryCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<CategoryResponse>(access);

        var category = new Category(command.WorkspaceId, command.Name);
        await categoryRepository.AddAsync(category, ct);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(CategoryResponse.From(category));
    }
}
