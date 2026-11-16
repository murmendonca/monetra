using FluentValidation;

namespace Monetra.Application.Queries.Dashboard;

public class GetDashboardQueryValidator : AbstractValidator<GetDashboardQuery>
{
    public GetDashboardQueryValidator()
    {
        RuleFor(q => q).Must(q => (q.FromYear, q.FromMonth, q.ToYear, q.ToMonth) is (null, null, null, null) or (not null, not null, not null, not null))
            .WithMessage("Informe o período completo (mês e ano de início e de fim) ou nenhum.");

        When(q => q.FromYear is not null, () =>
        {
            RuleFor(q => q.FromYear).InclusiveBetween(2000, 2100).WithMessage("Ano inicial inválido.");
            RuleFor(q => q.ToYear).InclusiveBetween(2000, 2100).WithMessage("Ano final inválido.");
            RuleFor(q => q.FromMonth).InclusiveBetween(1, 12).WithMessage("Mês inicial inválido.");
            RuleFor(q => q.ToMonth).InclusiveBetween(1, 12).WithMessage("Mês final inválido.");
            RuleFor(q => q)
                .Must(q => Index(q.ToYear, q.ToMonth) >= Index(q.FromYear, q.FromMonth))
                .WithMessage("O fim do período deve ser depois do início.")
                .Must(q => Index(q.ToYear, q.ToMonth) - Index(q.FromYear, q.FromMonth) < GetDashboardQuery.MaxMonths)
                .WithMessage($"O período pode ter no máximo {GetDashboardQuery.MaxMonths} meses.");
        });
    }

    private static int Index(int? year, int? month) => (year ?? 0) * 12 + (month ?? 1);
}
