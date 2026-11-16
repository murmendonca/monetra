using Monetra.Domain.Entities;

namespace Monetra.Domain.Models.Installments;

/// <summary>Parcelamento com quantas parcelas já foram pagas e quanto foi pago.</summary>
public record InstallmentPlanProgress(InstallmentPlan Plan, int PaidInstallments, decimal PaidAmount);
