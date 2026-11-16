using FluentValidation;
using Monetra.Application.Commands.Entries;
using Monetra.Domain.Entities;

namespace Monetra.Application.Commands.Installments;

public class CreateInstallmentPlanCommandValidator : AbstractValidator<CreateInstallmentPlanCommand>
{
    public CreateInstallmentPlanCommandValidator()
    {
        EntryRules.Apply(this, c => c.GroupId, c => c.Description, c => c.InstallmentAmount, c => c.DueDay, c => c.Notes);
        RuleFor(c => c.TotalInstallments).InclusiveBetween(1, InstallmentPlan.MaxInstallments)
            .WithMessage($"O número de parcelas deve estar entre 1 e {InstallmentPlan.MaxInstallments}.");
        RuleFor(c => c.FirstInstallmentNumber).GreaterThanOrEqualTo(1)
            .LessThanOrEqualTo(c => c.TotalInstallments)
            .WithMessage("A parcela inicial deve estar entre 1 e o total de parcelas.");
        RuleFor(c => c.FirstYear).InclusiveBetween(2000, 2100).WithMessage("Ano inválido.");
        RuleFor(c => c.FirstMonth).InclusiveBetween(1, 12).WithMessage("Mês inválido.");
    }
}
