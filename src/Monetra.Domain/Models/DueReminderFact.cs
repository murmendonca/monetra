namespace Monetra.Domain.Models;

/// <summary>Conta em aberto que vence no período, já com cada pessoa do espaço que deve ser avisada.</summary>
public record DueReminderFact(Guid UserId, int WorkspaceId, string WorkspaceName, string Description, decimal Amount, DateOnly DueDate);
