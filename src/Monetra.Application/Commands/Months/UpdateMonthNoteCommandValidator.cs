using FluentValidation;

namespace Monetra.Application.Commands.Months;

public class UpdateMonthNoteCommandValidator : AbstractValidator<UpdateMonthNoteCommand>
{
    public UpdateMonthNoteCommandValidator() => MonthNoteRules.Apply(this, c => c.Title, c => c.Content);
}
