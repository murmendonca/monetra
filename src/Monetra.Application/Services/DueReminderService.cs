using System.Globalization;
using Microsoft.Extensions.Logging;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Services;

public interface IDueReminderService
{
    /// <summary>Avisa, uma vez por dia e por aparelho, as contas em aberto que vencem hoje e amanhã.</summary>
    Task SendDailyAsync(CancellationToken ct = default);
}

public class DueReminderService(
    TimeProvider timeProvider,
    IPushSubscriptionRepository subscriptions,
    IEntryRepository entries,
    IPushSender sender,
    IUnitOfWork unitOfWork,
    ILogger<DueReminderService> logger) : IDueReminderService
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public async Task SendDailyAsync(CancellationToken ct = default)
    {
        if (sender.PublicKey is null)
            return;

        var today = BusinessCalendar.Today(timeProvider);
        var pending = await subscriptions.ListPendingForAsync(today, ct);
        if (pending.Count == 0)
            return;

        var userIds = pending.Select(s => s.UserId).Distinct().ToList();
        var facts = (await entries.ListDueForRemindersAsync(userIds, today, today.AddDays(1), ct)).ToLookup(f => f.UserId);

        var sent = 0;
        foreach (var subscription in pending)
        {
            var due = facts[subscription.UserId].ToList();
            // Sem nada vencendo, o dia também conta como avisado: não precisa consultar de novo até amanhã.
            if (due.Count > 0)
            {
                var result = await sender.SendAsync(subscription, Build(due, today), ct);
                if (result == PushDelivery.Gone)
                {
                    subscriptions.Remove(subscription);
                    continue;
                }

                if (result == PushDelivery.Failed)
                    continue;

                sent++;
            }

            subscription.MarkNotified(today);
        }

        await unitOfWork.CommitAsync(ct);
        if (sent > 0)
            logger.LogInformation("Avisos de vencimento enviados para {Count} aparelho(s)", sent);
    }

    /// <summary>Ex.: "Hoje: Internet (R$ 120,00) e Luz (R$ 210,00) · Amanhã: Escola (R$ 800,00)".</summary>
    public static PushNotification Build(IReadOnlyList<DueReminderFact> due, DateOnly today)
    {
        var total = due.Sum(f => f.Amount);
        var todayItems = due.Where(f => f.DueDate == today).OrderByDescending(f => f.Amount).ToList();
        var tomorrowItems = due.Where(f => f.DueDate > today).OrderByDescending(f => f.Amount).ToList();

        var title = todayItems.Count > 0
            ? $"{Plural(todayItems.Count, "conta vence", "contas vencem")} hoje"
            : $"{Plural(tomorrowItems.Count, "conta vence", "contas vencem")} amanhã";
        title += $" · {Money(total)}";

        var parts = new List<string>();
        if (todayItems.Count > 0)
            parts.Add($"Hoje: {List(todayItems)}");
        if (tomorrowItems.Count > 0)
            parts.Add($"Amanhã: {List(tomorrowItems)}");

        var month = due.OrderBy(f => f.DueDate).First().DueDate;
        return new PushNotification(title, string.Join(" · ", parts), $"/mes/{month.Year}/{month.Month}", $"vencimentos-{today:yyyy-MM-dd}");
    }

    private static string List(List<DueReminderFact> items)
    {
        const int shown = 3;
        var names = items.Take(shown).Select(f => $"{f.Description} ({Money(f.Amount)})").ToList();
        var text = names.Count > 1 ? $"{string.Join(", ", names[..^1])} e {names[^1]}" : names[0];
        return items.Count > shown ? $"{text} e mais {items.Count - shown}" : text;
    }

    private static string Plural(int count, string one, string many) => count == 1 ? $"1 {one}" : $"{count} {many}";

    private static string Money(decimal value) => value.ToString("C", PtBr).Replace(' ', ' ');
}
