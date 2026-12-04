using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>
/// Competência mensal de um espaço (equivale a uma aba da planilha).
/// </summary>
public class Month : Entity<int>
{
    private readonly List<Entry> _entries = [];
    private readonly List<MonthNote> _notes = [];

    public int WorkspaceId { get; private set; }

    /// <summary>Sempre o dia 1 do mês.</summary>
    public DateOnly Reference { get; private set; }

    public DateTime? ClosedAt { get; private set; }
    public IReadOnlyCollection<Entry> Entries => _entries;
    public IReadOnlyCollection<MonthNote> Notes => _notes;

    public bool IsClosed => ClosedAt is not null;

    private Month()
    { }

    public Month(int workspaceId, int year, int month)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
            throw new DomainException("Mês inválido.");

        WorkspaceId = workspaceId;
        Reference = new DateOnly(year, month, 1);
    }

    public DateOnly PreviousReference => Reference.AddMonths(-1);

    public MonthNote AddNote(string? title, string content, Guid userId)
    {
        EnsureOpen();
        var note = new MonthNote(this, title, content, userId);
        _notes.Add(note);
        return note;
    }

    public void UpdateNote(int noteId, string? title, string content, Guid userId)
    {
        EnsureOpen();
        FindNote(noteId).Update(title, content, userId);
    }

    public void RemoveNote(int noteId)
    {
        EnsureOpen();
        _notes.Remove(FindNote(noteId));
    }

    private MonthNote FindNote(int noteId) =>
        _notes.FirstOrDefault(n => n.Id == noteId) ?? throw new DomainException("Anotação não encontrada.");

    public void Close(DateTime utcNow)
    {
        EnsureOpen();
        ClosedAt = utcNow;
    }

    public void Reopen() => ClosedAt = null;

    public Entry AddEntry(Group group, string description, decimal amount, int? dueDay, string? notes, Guid userId) =>
        AddEntry(group, description, amount, dueDay, notes, userId, allowInactiveGroup: false);

    /// <summary>
    /// Lançamento que veio da planilha (histórico): entra mesmo num grupo desativado, que continua desativado
    /// e aparece nos meses que têm lançamentos dele.
    /// </summary>
    public Entry ImportEntry(Group group, string description, decimal amount, int? dueDay, string? notes, Guid userId) =>
        AddEntry(group, description, amount, dueDay, notes, userId, allowInactiveGroup: true);

    private Entry AddEntry(Group group, string description, decimal amount, int? dueDay, string? notes, Guid userId, bool allowInactiveGroup)
    {
        EnsureOpen();

        if (group.WorkspaceId != WorkspaceId)
            throw new DomainException("Grupo inválido para este espaço.");

        var entry = new Entry(this, group, description, amount, dueDay, notes, userId, allowInactiveGroup);
        _entries.Add(entry);
        return entry;
    }

    /// <summary>
    /// Copia os lançamentos avulsos de outro mês como pendentes (substitui o "duplicar aba" da planilha).
    /// Lançamentos de recorrências e parcelamentos não são copiados: eles são gerados pelos próprios modelos.
    /// </summary>
    public void CopyEntriesFrom(Month source, Guid userId)
    {
        EnsureOpen();

        if (source.WorkspaceId != WorkspaceId)
            throw new DomainException("O mês de origem é de outro espaço.");

        foreach (var entry in source.Entries.Where(e => !e.IsGenerated))
            _entries.Add(entry.CopyTo(this, userId));
    }

    /// <summary>Lança a recorrência neste mês, se ela se aplica e ainda não foi lançada. Retorna se lançou.</summary>
    public bool ApplyRecurrence(Recurrence recurrence, Guid userId)
    {
        if (IsClosed || recurrence.WorkspaceId != WorkspaceId || !recurrence.AppliesTo(Reference))
            return false;

        if (_entries.Any(e => (e.RecurrenceId == recurrence.Id && recurrence.Id != 0) || ReferenceEquals(e.Recurrence, recurrence)))
            return false;

        _entries.Add(Entry.FromRecurrence(this, recurrence, recurrence.Group ?? throw new DomainException("Grupo da recorrência não carregado."), userId));
        return true;
    }

    /// <summary>Lança a parcela correspondente a este mês, se houver e ainda não foi lançada. Retorna se lançou.</summary>
    public bool ApplyInstallment(InstallmentPlan plan, Guid userId)
    {
        if (IsClosed || plan.WorkspaceId != WorkspaceId || plan.InstallmentNumberFor(Reference) is not int number)
            return false;

        // Compra parcelada no cartão: a parcela entra como compra na fatura do cartão.
        if (plan.CardId is not null || plan.Card is not null)
        {
            var card = plan.Card ?? throw new DomainException("Cartão do parcelamento não carregado.");
            var bill = FindBill(card) ?? AddBill(card, userId);
            return bill.AddInstallmentPurchase(plan, number, userId);
        }

        if (_entries.Any(e => (e.InstallmentPlanId == plan.Id && plan.Id != 0) || ReferenceEquals(e.InstallmentPlan, plan)))
            return false;

        _entries.Add(Entry.FromInstallment(this, plan, plan.Group ?? throw new DomainException("Grupo do parcelamento não carregado."), number, userId));
        return true;
    }

    /// <summary>Cria a fatura do cartão neste mês (valor zero), se ainda não existir. Retorna se criou.</summary>
    public bool ApplyCard(Card card, Guid userId)
    {
        if (IsClosed || card.WorkspaceId != WorkspaceId || !card.Active || FindBill(card) is not null)
            return false;

        AddBill(card, userId);
        return true;
    }

    public Entry? FindBill(Card card) =>
        _entries.FirstOrDefault(e => (e.CardId == card.Id && card.Id != 0) || ReferenceEquals(e.Card, card));

    private Entry AddBill(Card card, Guid userId)
    {
        EnsureOpen();
        var bill = Entry.FromCard(this, card, userId);
        _entries.Add(bill);
        return bill;
    }

    public void EnsureOpen()
    {
        if (IsClosed)
            throw new DomainException("Este mês está fechado. Reabra o mês para alterar.");
    }

    /// <summary>Data de vencimento real do dia informado neste mês (dia 31 em fevereiro vira o último dia).</summary>
    public DateOnly DueDateFor(int dueDay)
    {
        var lastDay = DateTime.DaysInMonth(Reference.Year, Reference.Month);
        return new DateOnly(Reference.Year, Reference.Month, Math.Min(dueDay, lastDay));
    }
}
