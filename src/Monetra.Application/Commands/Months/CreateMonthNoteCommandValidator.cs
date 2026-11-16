using FluentValidation;

namespace Monetra.Application.Commands.Months;

public class CreateMonthNoteCommandValidator : AbstractValidator<CreateMonthNoteCommand>
{
    public CreateMonthNoteCommandValidator() => MonthNoteRules.Apply(this, c => c.Title, c => c.Content);
}
