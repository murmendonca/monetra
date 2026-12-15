using FluentValidation;
using Monetra.Application.Commands.Entries;

namespace Monetra.Application.Commands.Installments;

public class UpdateInstallmentPlanCommandValidator : AbstractValidator<UpdateInstallmentPlanCommand>
{
    public UpdateInstallmentPlanCommandValidator()
    {
        EntryRules.Apply(this, c => c.GroupId, c => c.Description, c => c.InstallmentAmount, c => c.DueDay, c => c.Notes);
        RuleFor(c => c.TotalInstallments).InclusiveBetween(1, Monetra.Domain.Entities.InstallmentPlan.MaxInstallments).When(c => c.TotalInstallments is not null)
            .WithMessage($"O número de parcelas deve estar entre 1 e {Monetra.Domain.Entities.InstallmentPlan.MaxInstallments}.");
        RuleForEach(c => c.InstallmentAmounts).GreaterThan(0).WithMessage("O valor de cada parcela deve ser maior que zero.");
        RuleFor(c => c).Must(c => (c.FromYear is null) == (c.FromMonth is null))
            .WithMessage("Informe o ano e o mês de início juntos.");
        RuleFor(c => c.FromMonth).InclusiveBetween(1, 12).When(c => c.FromMonth is not null)
            .WithMessage("O mês de início deve estar entre 1 e 12.");
        RuleFor(c => c.FromYear).InclusiveBetween(2000, 2100).When(c => c.FromYear is not null)
            .WithMessage("Ano de início inválido.");
    }
}
