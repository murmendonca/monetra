using FluentValidation;

namespace Monetra.Application.Commands.Entries;

public class CreateEntryCommandValidator : AbstractValidator<CreateEntryCommand>
{
    public CreateEntryCommandValidator() =>
        EntryRules.Apply(this, c => c.GroupId, c => c.Description, c => c.Amount, c => c.DueDay, c => c.Notes);
}
