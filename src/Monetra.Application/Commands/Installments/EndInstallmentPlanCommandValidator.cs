using FluentValidation;

namespace Monetra.Application.Commands.Installments;

public class EndInstallmentPlanCommandValidator : AbstractValidator<EndInstallmentPlanCommand>
{
    public EndInstallmentPlanCommandValidator()
    {
        RuleFor(c => c.LastYear).InclusiveBetween(2000, 2100).WithMessage("Ano inválido.");
        RuleFor(c => c.LastMonth).InclusiveBetween(1, 12).WithMessage("Mês inválido.");
    }
}
