using FluentValidation;
using Monetra.Application.Commands.Entries;

namespace Monetra.Application.Commands.Installments;

public class UpdateInstallmentPlanCommandValidator : AbstractValidator<UpdateInstallmentPlanCommand>
{
    public UpdateInstallmentPlanCommandValidator() =>
        EntryRules.Apply(this, c => c.GroupId, c => c.Description, c => c.InstallmentAmount, c => c.DueDay, c => c.Notes);
}
