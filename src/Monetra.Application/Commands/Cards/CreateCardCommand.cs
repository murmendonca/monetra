using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Cards;

/// <summary>Cadastra um cartão e cria a fatura dele nos meses abertos a partir do mês atual.</summary>
public class CreateCardCommand : BaseCommand<CardResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    public int GroupId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Holder { get; set; }
    public int DueDay { get; set; }

    /// <summary>Dia de fechamento da fatura (opcional).</summary>
    public int? ClosingDay { get; set; }
    public bool IsThirdParty { get; set; }
}
