using FluentValidation;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Entries;

public class UpdateEntryCommandValidator : AbstractValidator<UpdateEntryCommand>
{
    public UpdateEntryCommandValidator()
    {
        EntryRules.Apply(this, c => c.GroupId, c => c.Description, c => c.Amount, c => c.DueDay, c => c.Notes);

        RuleFor(c => c)
            .Must(c => c.CurrentInstallment.HasValue == c.TotalInstallments.HasValue)
            .WithMessage("Informe a parcela atual e o total de parcelas.");

        When(c => c.TotalInstallments.HasValue && c.CurrentInstallment.HasValue, () =>
        {
            RuleFor(c => c.TotalInstallments!.Value)
                .InclusiveBetween(2, InstallmentPlan.MaxInstallments)
                .WithMessage($"O total de parcelas deve estar entre 2 e {InstallmentPlan.MaxInstallments}.");

            RuleFor(c => c.CurrentInstallment!.Value)
                .GreaterThanOrEqualTo(1).WithMessage("A parcela atual deve ser 1 ou mais.")
                .LessThanOrEqualTo(c => c.TotalInstallments!.Value).WithMessage("A parcela atual não pode passar do total de parcelas.");
        });
    }
}
