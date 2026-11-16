using Monetra.Domain.Enums;

namespace Monetra.Domain.Models.Dashboard;

/// <summary>Um lançamento achatado para análise (sem carregar o agregado inteiro).</summary>
public record EntryFact(
    DateOnly Reference,
    int GroupId,
    string GroupName,
    int GroupSortOrder,
    EntryKind Kind,
    string Description,
    decimal Amount,
    bool Paid);
