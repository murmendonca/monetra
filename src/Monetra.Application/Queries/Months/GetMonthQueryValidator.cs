using FluentValidation;

namespace Monetra.Application.Queries.Months;

public class GetMonthQueryValidator : AbstractValidator<GetMonthQuery>
{
    public GetMonthQueryValidator()
    {
        RuleFor(q => q.Year).InclusiveBetween(2000, 2100).WithMessage("Ano inválido.");
        RuleFor(q => q.Month).InclusiveBetween(1, 12).WithMessage("Mês inválido.");
    }
}
