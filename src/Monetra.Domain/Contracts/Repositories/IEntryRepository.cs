using Monetra.Domain.Entities;
using Monetra.Domain.Models;
using Monetra.Domain.Models.Dashboard;

namespace Monetra.Domain.Contracts.Repositories;

public interface IEntryRepository : IBaseRepository<Entry, int>
{
    /// <summary>Lançamento com o mês e o grupo carregados.</summary>
    Task<Entry?> FindAsync(int workspaceId, int entryId, CancellationToken ct = default);

    Task<int> CountPaidInstallmentsAsync(int planId, CancellationToken ct = default);

    /// <summary>Número da maior parcela já paga do parcelamento (lançamento pago ou compra em fatura paga); 0 se nenhuma.</summary>
    Task<int> HighestPaidInstallmentAsync(int planId, CancellationToken ct = default);

    /// <summary>Lançamentos dos meses entre as duas referências (inclusive), achatados para os gráficos.</summary>
    /// <summary>Despesas sem parcelamento cadastrado cuja observação diz "parcela n/total".</summary>
    Task<IReadOnlyList<InstallmentNoteFact>> ListInstallmentNotesAsync(int workspaceId, CancellationToken ct = default);

    Task<IReadOnlyList<EntryFact>> ListFactsAsync(int workspaceId, DateOnly fromReference, DateOnly toReference, CancellationToken ct = default);

    /// <summary>Quanto já foi guardado (lançamentos de reserva marcados como guardados) nos meses antes de <paramref name="beforeReference"/>.</summary>
    Task<decimal> SumSavedReserveAsync(int workspaceId, DateOnly beforeReference, CancellationToken ct = default);

    /// <summary>Gastos do período quebrados por categoria (faturas divididas pelas compras).</summary>
    Task<IReadOnlyList<CategoryFact>> ListCategoryFactsAsync(int workspaceId, DateOnly fromReference, DateOnly toReference, CancellationToken ct = default);

    /// <summary>
    /// Despesas em aberto com vencimento entre as duas datas (inclusive), uma linha por pessoa do espaço
    /// entre as informadas.
    /// </summary>
    Task<IReadOnlyList<DueReminderFact>> ListDueForRemindersAsync(IReadOnlyCollection<Guid> userIds, DateOnly from, DateOnly to, CancellationToken ct = default);
}
