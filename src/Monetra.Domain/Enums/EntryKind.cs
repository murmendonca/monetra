namespace Monetra.Domain.Enums;

public enum EntryKind
{
    Income = 1,
    Expense = 2,

    /// <summary>
    /// Dinheiro guardado (reserva de emergência, poupança...): sai do caixa do mês, mas não é gasto.
    /// Fica fora de "Saídas" e dos gráficos de gastos, e o que já foi guardado soma no total da reserva.
    /// </summary>
    Reserve = 3
}
