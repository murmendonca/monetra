using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Entries;

public class UpdateEntryCommandHandler(
    IWorkspaceAccessService accessService,
    ICategoryRepository categoryRepository,
    IEntryRepository entryRepository,
    IGroupRepository groupRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateEntryCommand, Result<EntryResponse>>
{
    public async Task<Result<EntryResponse>> Handle(UpdateEntryCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<EntryResponse>(access);

        var (categoryFound, category) = await CategoryLookup.FindAsync(categoryRepository, command.WorkspaceId, command.CategoryId, ct);
        if (!categoryFound)
            return Result.Failure<EntryResponse>(CategoryLookup.NotFound);

        var entry = await entryRepository.FindAsync(command.WorkspaceId, command.EntryId, ct);
        if (entry is null)
            return Result.NotFound<EntryResponse>("Lançamento não encontrado.");

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<EntryResponse>("Grupo não encontrado.");

        entry.Update(group, command.Description, command.Amount, command.DueDay, command.Notes, currentUser.UserId);
        entry.SetCategory(category, currentUser.UserId);
        await unitOfWork.CommitAsync(ct);

        return Result.Success(EntryResponse.From(entry, BusinessCalendar.Today(timeProvider)));
    }
}
