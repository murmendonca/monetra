using Monetra.Domain.Enums;
using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>Lançamento de um mês: uma entrada (receita) ou uma despesa.</summary>
public class Entry : Entity<int>
{
    public const int DescriptionMaxLength = 120;
    public const int NotesMaxLength = 500;
    public const decimal MaxAmount = 999_999_999.99m;

    public int WorkspaceId { get; private set; }
    public int MonthId { get; private set; }
    public int GroupId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public int? DueDay { get; private set; }
    public DateOnly? PaidOn { get; private set; }
    public string? Notes { get; private set; }
    public Guid CreatedBy { get; private set; }
    public Guid UpdatedBy { get; private set; }

    public Month? Month { get; private set; }
    public Group? Group { get; private set; }

    private Entry()
    { }

    internal Entry(Month month, Group group, string description, decimal amount, int? dueDay, string? notes, Guid userId)
    {
        Month = month;
        WorkspaceId = month.WorkspaceId;
        MonthId = month.Id;
        SetGroup(group);
        SetData(description, amount, dueDay, notes);
        CreatedBy = UpdatedBy = userId;
    }

    public bool IsPaid => PaidOn is not null;

    public void Update(Group group, string description, decimal amount, int? dueDay, string? notes, Guid userId)
    {
        EnsureMonthOpen();
        SetGroup(group);
        SetData(description, amount, dueDay, notes);
        UpdatedBy = userId;
    }

    public void MarkPaid(DateOnly paidOn, Guid userId)
    {
        EnsureMonthOpen();
        PaidOn = paidOn;
        UpdatedBy = userId;
    }

    public void MarkUnpaid(Guid userId)
    {
        EnsureMonthOpen();
        PaidOn = null;
        UpdatedBy = userId;
    }

    /// <summary>
    /// Pago se tem data de pagamento; atrasado se o vencimento já passou (no fuso de São Paulo);
    /// caso contrário, pendente.
    /// </summary>
    public EntryStatus StatusOn(DateOnly today)
    {
        if (IsPaid)
            return EntryStatus.Paid;

        if (DueDay is int day && Month is not null && Month.DueDateFor(day) < today)
            return EntryStatus.Overdue;

        return EntryStatus.Pending;
    }

    internal Entry CopyTo(Month target, Guid userId) =>
        new(target, Group ?? throw new DomainException("Grupo do lançamento não carregado."),
            Description, Amount, DueDay, Notes, userId);

    internal void EnsureMonthOpen()
    {
        if (Month is null)
            throw new DomainException("Mês do lançamento não carregado.");

        Month.EnsureOpen();
    }

    private void SetGroup(Group group)
    {
        if (group.WorkspaceId != WorkspaceId)
            throw new DomainException("Grupo inválido para este espaço.");

        if (!group.Active)
            throw new DomainException("Este grupo está inativo.");

        Group = group;
        GroupId = group.Id;
    }

    private void SetData(string description, decimal amount, int? dueDay, string? notes)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("A descrição é obrigatória.");

        var trimmed = description.Trim();
        if (trimmed.Length > DescriptionMaxLength)
            throw new DomainException($"A descrição deve ter no máximo {DescriptionMaxLength} caracteres.");

        if (amount < 0 || amount > MaxAmount)
            throw new DomainException("Valor inválido.");

        if (decimal.Round(amount, 2) != amount)
            throw new DomainException("O valor deve ter no máximo 2 casas decimais.");

        if (dueDay is < 1 or > 31)
            throw new DomainException("O dia de vencimento deve estar entre 1 e 31.");

        var cleanNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (cleanNotes?.Length > NotesMaxLength)
            throw new DomainException($"A observação deve ter no máximo {NotesMaxLength} caracteres.");

        Description = trimmed;
        Amount = amount;
        DueDay = dueDay;
        Notes = cleanNotes;
    }
}
