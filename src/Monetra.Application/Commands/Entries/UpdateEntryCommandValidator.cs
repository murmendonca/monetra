using FluentValidation;

namespace Monetra.Application.Commands.Entries;

public class UpdateEntryCommandValidator : AbstractValidator<UpdateEntryCommand>
{
    public UpdateEntryCommandValidator() =>
        EntryRules.Apply(this, c => c.GroupId, c => c.Description, c => c.Amount, c => c.DueDay, c => c.Notes);
}
