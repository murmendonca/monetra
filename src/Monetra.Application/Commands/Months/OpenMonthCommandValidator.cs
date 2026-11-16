using FluentValidation;

namespace Monetra.Application.Commands.Months;

public class OpenMonthCommandValidator : AbstractValidator<OpenMonthCommand>
{
    public OpenMonthCommandValidator()
    {
        RuleFor(c => c.Year).InclusiveBetween(2000, 2100).WithMessage("Ano inválido.");
        RuleFor(c => c.Month).InclusiveBetween(1, 12).WithMessage("Mês inválido.");
    }
}
