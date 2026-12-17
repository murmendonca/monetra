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

        RuleFor(c => c.InstallmentAmounts)
            .Null().When(c => !c.TotalInstallments.HasValue)
            .WithMessage("Valores por parcela só valem ao transformar em parcelamento.");

        RuleFor(c => c)
            .Must(c => !(c.MakeRecurring && c.TotalInstallments.HasValue))
            .WithMessage("Escolha fixo ou parcelado, não os dois.");

        RuleFor(c => c.RecurringMonths)
            .InclusiveBetween(1, 480).When(c => c.MakeRecurring && c.RecurringMonths is not null)
            .WithMessage("Informe de 1 a 480 meses.");

        When(c => c.TotalInstallments.HasValue && c.CurrentInstallment.HasValue, () =>
        {
            RuleFor(c => c.TotalInstallments!.Value)
                .InclusiveBetween(2, InstallmentPlan.MaxInstallments)
                .WithMessage($"O total de parcelas deve estar entre 2 e {InstallmentPlan.MaxInstallments}.");

            RuleFor(c => c.CurrentInstallment!.Value)
                .GreaterThanOrEqualTo(1).WithMessage("A parcela atual deve ser 1 ou mais.")
                .LessThanOrEqualTo(c => c.TotalInstallments!.Value).WithMessage("A parcela atual não pode passar do total de parcelas.");

            RuleFor(c => c.InstallmentAmounts)
                .Must((c, amounts) => amounts!.Count == c.TotalInstallments!.Value)
                .When(c => c.InstallmentAmounts is { Count: > 0 })
                .WithMessage("Informe o valor de cada parcela.");
        });
    }
}
