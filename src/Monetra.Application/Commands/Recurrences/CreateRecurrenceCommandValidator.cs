using FluentValidation;
using Monetra.Application.Commands.Entries;

namespace Monetra.Application.Commands.Recurrences;

public class CreateRecurrenceCommandValidator : AbstractValidator<CreateRecurrenceCommand>
{
    public CreateRecurrenceCommandValidator()
    {
        EntryRules.Apply(this, c => c.GroupId, c => c.Description, c => c.Amount, c => c.DueDay, c => c.Notes);
        RuleFor(c => c.StartYear).InclusiveBetween(2000, 2100).WithMessage("Ano inicial inválido.");
        RuleFor(c => c.StartMonth).InclusiveBetween(1, 12).WithMessage("Mês inicial inválido.");
    }
}
