using System.Text.RegularExpressions;
using Monetra.Domain.Enums;
using Monetra.Domain.Models.Dashboard;
using Monetra.Domain.Shared;

namespace Monetra.Application.Responses;

public record InstallmentOutlookItemResponse(
    string Description,
    string GroupName,
    decimal InstallmentAmount,
    bool VariableAmounts,
    int RemainingInstallments,
    decimal RemainingAmount,
    int LastYear,
    int LastMonth,
    bool FromNotes);

public record InstallmentOutlookMonthResponse(int Year, int Month, decimal Amount);

/// <summary>Quanto ainda falta pagar de parcelas, a partir do mês atual, e até quando.</summary>
public partial record InstallmentOutlookResponse(
    decimal TotalRemaining,
    decimal CurrentMonthAmount,
    int? EndYear,
    int? EndMonth,
    IReadOnlyList<InstallmentOutlookItemResponse> Items,
    IReadOnlyList<InstallmentOutlookMonthResponse> Months)
{
    [GeneratedRegex(@"parcela\s+(?<n>\d+)\s*/\s*(?<t>\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex InstallmentPattern();

    private static decimal AmountOf(InstallmentPlanResponse plan, int number) =>
        plan.InstallmentAmounts is { } amounts && number >= 1 && number <= amounts.Count ? amounts[number - 1] : plan.InstallmentAmount;

    private sealed record Item(InstallmentOutlookItemResponse Response, IReadOnlyList<(DateOnly Month, decimal Amount)> Schedule);

    /// <param name="currentMonth">Dia 1 do mês atual.</param>
    /// <param name="plans">Parcelamentos cadastrados (já com parcelas pagas contadas).</param>
    /// <param name="noteFacts">Lançamentos que só dizem "parcela n/total" na observação (histórico da planilha).</param>
    public static InstallmentOutlookResponse Build(
        DateOnly currentMonth,
        IEnumerable<InstallmentPlanResponse> plans,
        IEnumerable<InstallmentNoteFact> noteFacts)
    {
        var items = new List<Item>();

        // Cadastrados: as parcelas que faltam são as últimas até o fim do parcelamento.
        foreach (var plan in plans.Where(p => p.Kind == EntryKind.Expense && p.RemainingInstallments > 0))
        {
            var last = MonthMath.FirstDay(plan.LastYear, plan.LastMonth);
            var lastNumber = plan.PaidInstallments + plan.RemainingInstallments;
            var schedule = Enumerable.Range(0, plan.RemainingInstallments)
                .Select(i => (Month: last.AddMonths(-i), Number: lastNumber - i))
                .Where(x => x.Month >= currentMonth)
                .Select(x => (m: x.Month, AmountOf(plan, x.Number)))
                .OrderBy(x => x.m)
                .ToList();
            if (schedule.Count == 0) continue;

            items.Add(new Item(
                new InstallmentOutlookItemResponse(plan.CardName is null ? plan.Description : $"{plan.Description} ({plan.CardName})",
                    plan.GroupName, plan.InstallmentAmount, plan.InstallmentAmounts is not null, schedule.Count, schedule.Sum(x => x.Item2), last.Year, last.Month, FromNotes: false),
                schedule));
        }

        // Da planilha: vale a última vez que a descrição aparece; dali em diante, faltam (total − n) parcelas.
        foreach (var group in noteFacts.GroupBy(f => f.Description.Trim().ToUpperInvariant()))
        {
            var parsed = group
                .Select(f => (Fact: f, Match: InstallmentPattern().Match(f.Notes)))
                .Where(x => x.Match.Success)
                .OrderBy(x => x.Fact.Reference)
                .ToList();
            if (parsed.Count == 0) continue;

            var latest = parsed[^1];
            var number = int.Parse(latest.Match.Groups["n"].Value);
            var total = int.Parse(latest.Match.Groups["t"].Value);
            var after = Math.Max(total - number, 0);

            var schedule = parsed
                .Where(x => !x.Fact.Paid && x.Fact.Reference >= currentMonth)
                .Select(x => (x.Fact.Reference, x.Fact.Amount))
                .Concat(Enumerable.Range(1, after).Select(i => (latest.Fact.Reference.AddMonths(i), latest.Fact.Amount)))
                .Where(x => x.Item1 >= currentMonth)
                .OrderBy(x => x.Item1)
                .ToList();
            if (schedule.Count == 0) continue;

            var end = schedule[^1].Item1;
            items.Add(new Item(
                new InstallmentOutlookItemResponse(latest.Fact.Description.Trim(), latest.Fact.GroupName, latest.Fact.Amount, VariableAmounts: false,
                    schedule.Count, schedule.Sum(x => x.Item2), end.Year, end.Month, FromNotes: true),
                schedule));
        }

        var months = items
            .SelectMany(i => i.Schedule)
            .GroupBy(x => x.Month)
            .OrderBy(g => g.Key)
            .Select(g => new InstallmentOutlookMonthResponse(g.Key.Year, g.Key.Month, g.Sum(x => x.Amount)))
            .ToList();

        var ordered = items.Select(i => i.Response)
            .OrderByDescending(i => i.RemainingAmount)
            .ThenBy(i => i.Description)
            .ToList();

        var endMonth = months.LastOrDefault();
        return new InstallmentOutlookResponse(
            ordered.Sum(i => i.RemainingAmount),
            months.FirstOrDefault(m => m.Year == currentMonth.Year && m.Month == currentMonth.Month)?.Amount ?? 0,
            endMonth?.Year,
            endMonth?.Month,
            ordered,
            months);
    }
}
