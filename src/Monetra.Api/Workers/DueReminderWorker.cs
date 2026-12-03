using Monetra.Application.Services;
using Monetra.Domain.Shared;

namespace Monetra.Api.Workers;

/// <summary>
/// A cada 15 minutos, a partir das 9h (São Paulo), manda o aviso do dia para quem ainda não recebeu.
/// Se a API estiver fora do ar às 9h, o aviso sai assim que ela voltar; cada aparelho recebe no máximo um por dia.
/// </summary>
public class DueReminderWorker(IServiceScopeFactory scopes, TimeProvider timeProvider, ILogger<DueReminderWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);
    private const int StartHour = 9;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);
        do
        {
            var now = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), BusinessCalendar.TimeZone);
            if (now.Hour < StartHour)
                continue;

            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IDueReminderService>().SendDailyAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falha ao enviar os avisos de vencimento");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
