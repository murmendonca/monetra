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
    public int? RecurrenceId { get; private set; }
    public int? InstallmentPlanId { get; private set; }
    public int? InstallmentNumber { get; private set; }
    public Guid CreatedBy { get; private set; }
    public Guid UpdatedBy { get; private set; }

    public Month? Month { get; private set; }
    public Group? Group { get; private set; }
    public InstallmentPlan? InstallmentPlan { get; private set; }
    public Recurrence? Recurrence { get; private set; }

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
    public bool IsGenerated => RecurrenceId is not null || InstallmentPlanId is not null || Recurrence is not null || InstallmentPlan is not null;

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

    internal static Entry FromRecurrence(Month month, Recurrence recurrence, Group group, Guid userId)
    {
        // A navegação garante o vínculo mesmo quando a recorrência acabou de ser criada (Id ainda 0).
        return new Entry(month, group, recurrence.Description, recurrence.Amount, recurrence.DueDay, recurrence.Notes, userId)
        {
            Recurrence = recurrence,
            RecurrenceId = recurrence.Id == 0 ? null : recurrence.Id
        };
    }

    internal static Entry FromInstallment(Month month, InstallmentPlan plan, Group group, int number, Guid userId)
    {
        return new Entry(month, group, plan.Description, plan.InstallmentAmount, plan.DueDay, plan.Notes, userId)
        {
            InstallmentPlan = plan,
            InstallmentPlanId = plan.Id == 0 ? null : plan.Id,
            InstallmentNumber = number
        };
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
        EntryData.Validate(description, amount, dueDay, notes);
        Description = description.Trim();
        Amount = amount;
        DueDay = dueDay;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
}
