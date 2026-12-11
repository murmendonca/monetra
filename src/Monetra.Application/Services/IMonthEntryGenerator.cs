using Monetra.Domain.Entities;

namespace Monetra.Application.Services;

/// <summary>Lança recorrências e parcelas nos meses (ao abrir um mês ou ao criar um modelo novo).</summary>
public interface IMonthEntryGenerator
{
    /// <summary>Aplica todas as recorrências e parcelas que caem no mês.</summary>
    Task ApplyTemplatesAsync(Month month, Guid userId, CancellationToken ct = default);

    /// <summary>Lança a recorrência nos meses já abertos a partir do início dela. Retorna quantos meses recebeu.</summary>
    Task<int> ApplyToOpenMonthsAsync(Recurrence recurrence, Guid userId, CancellationToken ct = default);

    /// <summary>Lança as parcelas nos meses já abertos que o parcelamento cobre. Retorna quantos meses recebeu.</summary>
    Task<int> ApplyToOpenMonthsAsync(InstallmentPlan plan, Guid userId, CancellationToken ct = default);

    /// <summary>Cria a fatura do cartão nos meses abertos a partir de <paramref name="from"/>. Retorna quantas criou.</summary>
    Task<int> ApplyToOpenMonthsAsync(Card card, DateOnly from, Guid userId, CancellationToken ct = default);

    /// <summary>Faturas não pagas do cartão em meses abertos a partir de <paramref name="from"/>.</summary>
    Task<IReadOnlyList<Entry>> PendingBillsAsync(Card card, DateOnly from, CancellationToken ct = default);

    /// <summary>Lançamentos pendentes (não pagos) da recorrência em meses abertos a partir de <paramref name="from"/>.</summary>
    Task<IReadOnlyList<Entry>> PendingEntriesAsync(Recurrence recurrence, DateOnly from, CancellationToken ct = default);

    /// <summary>Parcelas pendentes (não pagas) em meses abertos a partir de <paramref name="from"/>.</summary>
    Task<IReadOnlyList<Entry>> PendingEntriesAsync(InstallmentPlan plan, DateOnly from, CancellationToken ct = default);

    /// <summary>
    /// Deixa os meses abertos de acordo com o fim atual do parcelamento (total mudou ou foi encerrado antes):
    /// lança as parcelas que faltam e tira as que passaram do fim e ainda não foram pagas. Compras de cartão saem
    /// da fatura aqui; os lançamentos a excluir são devolvidos para quem chama remover.
    /// </summary>
    Task<IReadOnlyList<Entry>> FitToPlanEndAsync(InstallmentPlan plan, Guid userId, CancellationToken ct = default);
}
