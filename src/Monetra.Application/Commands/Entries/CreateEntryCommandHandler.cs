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

public class CreateEntryCommandHandler(
    IWorkspaceAccessService accessService,
    ICategoryRepository categoryRepository,
    IMonthRepository monthRepository,
    IGroupRepository groupRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<CreateEntryCommand, Result<EntryResponse>>
{
    public async Task<Result<EntryResponse>> Handle(CreateEntryCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<EntryResponse>(access);

        var (categoryFound, category) = await CategoryLookup.FindAsync(categoryRepository, command.WorkspaceId, command.CategoryId, ct);
        if (!categoryFound)
            return Result.Failure<EntryResponse>(CategoryLookup.NotFound);

        var month = await monthRepository.FindAsync(command.WorkspaceId, command.MonthId, ct);
        if (month is null)
            return Result.NotFound<EntryResponse>("Mês não encontrado.");

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<EntryResponse>("Grupo não encontrado.");

        var today = BusinessCalendar.Today(timeProvider);
        var entry = month.AddEntry(group, command.Description, command.Amount, command.DueDay, command.Notes, currentUser.UserId);
        entry.SetCategory(category, currentUser.UserId);
        if (command.Paid)
            entry.MarkPaid(today, currentUser.UserId);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(EntryResponse.From(entry, today));
    }
}
