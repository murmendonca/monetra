namespace Monetra.Application.Responses;

/// <summary>Quanto foi apagado ao limpar os meses do espaço.</summary>
public record ClearWorkspaceMonthsResponse(int Months, int Entries, int Recurrences, int InstallmentPlans);
