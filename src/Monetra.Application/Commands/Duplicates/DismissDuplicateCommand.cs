using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Duplicates;

/// <summary>"Não é repetido": deixa de marcar esse par de nomes como possível repetição.</summary>
public class DismissDuplicateCommand : BaseCommand<DuplicateDismissalResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    /// <summary>Os dois nomes normalizados, em ordem, unidos por "|" (ex.: "luz|luz").</summary>
    public string Key { get; set; } = string.Empty;
}
