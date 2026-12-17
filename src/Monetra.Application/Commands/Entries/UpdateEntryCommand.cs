using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Entries;

public class UpdateEntryCommand : BaseCommand<EntryResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int EntryId { get; set; }

    public int GroupId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int? DueDay { get; set; }
    public string? Notes { get; set; }

    /// <summary>Categoria opcional (nulo = sem categoria).</summary>
    public int? CategoryId { get; set; }

    /// <summary>
    /// Só para lançamento avulso: transforma em parcelamento, sendo este lançamento a parcela <see cref="CurrentInstallment"/>
    /// de <see cref="TotalInstallments"/>. As parcelas seguintes entram nos meses abertos depois deste.
    /// </summary>
    public int? CurrentInstallment { get; set; }

    public int? TotalInstallments { get; set; }

    /// <summary>
    /// Com <see cref="TotalInstallments"/>: valor de cada parcela, da 1 até o total (parcelas com valores diferentes).
    /// Nulo ou vazio = todas valem <see cref="Amount"/>. O valor deste lançamento passa a ser o da parcela atual.
    /// </summary>
    public List<decimal>? InstallmentAmounts { get; set; }

    /// <summary>
    /// Só para lançamento avulso: transforma em fixo a partir deste mês. As cópias avulsas dos meses abertos seguintes
    /// (mesmo grupo e descrição) passam a fazer parte do fixo; nos outros meses abertos o fixo é lançado.
    /// </summary>
    public bool MakeRecurring { get; set; }

    /// <summary>Com <see cref="MakeRecurring"/>: repete por estes meses, contando este (nulo = até encerrar).</summary>
    public int? RecurringMonths { get; set; }

    /// <summary>
    /// Só para lançamento avulso: leva o novo valor também às cópias avulsas dos meses abertos seguintes
    /// (mesmo grupo e descrição de antes da edição, ainda não pagas).
    /// </summary>
    public bool ApplyAmountToFollowing { get; set; }
}
