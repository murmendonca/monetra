namespace Monetra.Domain.Models.Dashboard;

/// <summary>Lançamento avulso marcado como parcela só na observação ("parcela 7/10"), como vem da planilha.</summary>
public record InstallmentNoteFact(DateOnly Reference, string Description, string GroupName, decimal Amount, bool Paid, string Notes);
