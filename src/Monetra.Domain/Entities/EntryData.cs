using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>Regras comuns a lançamentos, recorrências e parcelamentos.</summary>
internal static class EntryData
{
    public static void ValidateAmount(decimal amount)
    {
        if (amount < 0 || amount > Entry.MaxAmount)
            throw new DomainException("Valor inválido.");

        if (decimal.Round(amount, 2) != amount)
            throw new DomainException("O valor deve ter no máximo 2 casas decimais.");
    }

    public static void Validate(string description, decimal amount, int? dueDay, string? notes)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("A descrição é obrigatória.");

        if (description.Trim().Length > Entry.DescriptionMaxLength)
            throw new DomainException($"A descrição deve ter no máximo {Entry.DescriptionMaxLength} caracteres.");

        ValidateAmount(amount);

        if (dueDay is < 1 or > 31)
            throw new DomainException("O dia de vencimento deve estar entre 1 e 31.");

        if (!string.IsNullOrWhiteSpace(notes) && notes.Trim().Length > Entry.NotesMaxLength)
            throw new DomainException($"A observação deve ter no máximo {Entry.NotesMaxLength} caracteres.");
    }
}
