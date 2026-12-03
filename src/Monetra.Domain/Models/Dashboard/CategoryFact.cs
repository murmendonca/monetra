namespace Monetra.Domain.Models.Dashboard;

/// <summary>
/// Um pedaço de gasto atribuído a uma categoria (nula = sem categoria). Fatura de cartão vira vários pedaços:
/// um por compra detalhada e o resto não detalhado na categoria da própria fatura.
/// </summary>
public record CategoryFact(int? CategoryId, string? CategoryName, decimal Amount);
