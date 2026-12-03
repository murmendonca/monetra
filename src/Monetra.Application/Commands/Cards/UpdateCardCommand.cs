using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Cards;

/// <summary>Altera o cartão. Faturas não pagas a partir do mês atual recebem o novo nome e vencimento.</summary>
public class UpdateCardCommand : BaseCommand<CardResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    [JsonIgnore]
    public int CardId { get; set; }

    public int GroupId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Holder { get; set; }
    public int DueDay { get; set; }

    /// <summary>Dia de fechamento da fatura (opcional).</summary>
    public int? ClosingDay { get; set; }
    public bool IsThirdParty { get; set; }
}
