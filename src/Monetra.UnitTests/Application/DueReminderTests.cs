using Microsoft.Extensions.Logging.Abstractions;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Models;
using Moq;

namespace Monetra.UnitTests.Application;

public class DueReminderTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);
    private static readonly Guid Ana = Guid.NewGuid();

    private static DueReminderFact Due(string description, decimal amount, DateOnly date, Guid? user = null) =>
        new(user ?? Ana, 1, "Casa", description, amount, date);

    [Fact(DisplayName = "Aviso lista o que vence hoje e amanhã, com o total no título")]
    public void Build_TodayAndTomorrow()
    {
        var n = DueReminderService.Build([Due("Luz", 210m, Today), Due("Internet", 120m, Today), Due("Escola", 800m, Today.AddDays(1))], Today);

        Assert.Equal("2 contas vencem hoje · R$ 1.130,00", n.Title);
        Assert.Equal("Hoje: Luz (R$ 210,00) e Internet (R$ 120,00) · Amanhã: Escola (R$ 800,00)", n.Body);
        Assert.Equal("/mes/2026/12", n.Url);
    }

    [Fact(DisplayName = "Só amanhã: título fala de amanhã; mais de 3 contas viram \"e mais N\"")]
    public void Build_OnlyTomorrow_Truncates()
    {
        var tomorrow = Today.AddDays(1);
        var n = DueReminderService.Build([Due("A", 40m, tomorrow), Due("B", 30m, tomorrow), Due("C", 20m, tomorrow), Due("D", 10m, tomorrow)], Today);

        Assert.StartsWith("4 contas vencem amanhã", n.Title);
        Assert.Equal("Amanhã: A (R$ 40,00), B (R$ 30,00) e C (R$ 20,00) e mais 1", n.Body);
    }

    [Fact(DisplayName = "Envia uma vez por dia, marca como avisado e apaga aparelho que cancelou")]
    public async Task SendDaily_MarksAndRemovesGone()
    {
        var bob = Guid.NewGuid();
        var anaPhone = new PushSubscription(Ana, "https://push.example.com/ana", "k", "a");
        var bobPhone = new PushSubscription(bob, "https://push.example.com/bob", "k", "a");
        var carol = new PushSubscription(Guid.NewGuid(), "https://push.example.com/carol", "k", "a");

        var subscriptions = new Mock<IPushSubscriptionRepository>();
        subscriptions.Setup(r => r.ListPendingForAsync(Today, It.IsAny<CancellationToken>())).ReturnsAsync([anaPhone, bobPhone, carol]);
        var entries = new Mock<IEntryRepository>();
        entries.Setup(r => r.ListDueForRemindersAsync(It.IsAny<IReadOnlyCollection<Guid>>(), Today, Today.AddDays(1), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Due("Luz", 100m, Today), Due("Luz", 100m, Today, bob)]);
        var sender = new Mock<IPushSender>();
        sender.Setup(s => s.PublicKey).Returns("key");
        sender.Setup(s => s.SendAsync(anaPhone, It.IsAny<PushNotification>(), It.IsAny<CancellationToken>())).ReturnsAsync(PushDelivery.Sent);
        sender.Setup(s => s.SendAsync(bobPhone, It.IsAny<PushNotification>(), It.IsAny<CancellationToken>())).ReturnsAsync(PushDelivery.Gone);
        var unitOfWork = new Mock<IUnitOfWork>();

        // 12h em São Paulo = 15h UTC.
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 3, 15, 0, 0, TimeSpan.Zero));
        var service = new DueReminderService(clock, subscriptions.Object, entries.Object, sender.Object, unitOfWork.Object, NullLogger<DueReminderService>.Instance);

        await service.SendDailyAsync();

        Assert.Equal(Today, anaPhone.LastNotifiedOn);
        subscriptions.Verify(r => r.Remove(bobPhone), Times.Once);
        // Carol não tem nada vencendo: não recebe nada, mas o dia conta como verificado.
        sender.Verify(s => s.SendAsync(carol, It.IsAny<PushNotification>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(Today, carol.LastNotifiedOn);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "Sem chaves configuradas não faz nada")]
    public async Task SendDaily_DisabledWithoutKeys()
    {
        var subscriptions = new Mock<IPushSubscriptionRepository>();
        var sender = new Mock<IPushSender>();
        var service = new DueReminderService(TimeProvider.System, subscriptions.Object, Mock.Of<IEntryRepository>(), sender.Object, Mock.Of<IUnitOfWork>(), NullLogger<DueReminderService>.Instance);

        await service.SendDailyAsync();

        subscriptions.VerifyNoOtherCalls();
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
