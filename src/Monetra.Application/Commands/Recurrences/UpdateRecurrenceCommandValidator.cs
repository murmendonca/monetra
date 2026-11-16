using FluentValidation;
using Monetra.Application.Commands.Entries;

namespace Monetra.Application.Commands.Recurrences;

public class UpdateRecurrenceCommandValidator : AbstractValidator<UpdateRecurrenceCommand>
{
    public UpdateRecurrenceCommandValidator() =>
        EntryRules.Apply(this, c => c.GroupId, c => c.Description, c => c.Amount, c => c.DueDay, c => c.Notes);
}
