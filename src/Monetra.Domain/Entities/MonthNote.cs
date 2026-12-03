using Monetra.Domain.Exceptions;

namespace Monetra.Domain.Entities;

/// <summary>Anotação livre de um mês (lembretes, simulações, combinados). Um mês pode ter várias.</summary>
public class MonthNote : Entity<int>, IUserAudited
{
    public const int TitleMaxLength = 120;
    public const int ContentMaxLength = 4000;

    public int MonthId { get; private set; }
    public Month? Month { get; private set; }
    public string? Title { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public Guid CreatedBy { get; private set; }
    public Guid UpdatedBy { get; private set; }

    private MonthNote()
    { }

    internal MonthNote(Month month, string? title, string content, Guid userId)
    {
        Month = month;
        MonthId = month.Id;
        CreatedBy = userId;
        Apply(title, content, userId);
    }

    internal void Update(string? title, string content, Guid userId) => Apply(title, content, userId);

    private void Apply(string? title, string content, Guid userId)
    {
        var trimmedTitle = string.IsNullOrWhiteSpace(title) ? null : title.Trim();
        if (trimmedTitle?.Length > TitleMaxLength)
            throw new DomainException($"O título deve ter no máximo {TitleMaxLength} caracteres.");

        if (string.IsNullOrWhiteSpace(content))
            throw new DomainException("A anotação não pode ficar vazia.");

        var trimmedContent = content.Trim();
        if (trimmedContent.Length > ContentMaxLength)
            throw new DomainException($"A anotação deve ter no máximo {ContentMaxLength} caracteres.");

        Title = trimmedTitle;
        Content = trimmedContent;
        UpdatedBy = userId;
        MarkUpdated(DateTime.UtcNow);
    }

    void IUserAudited.StampCreatedBy(Guid userId)
    {
        if (CreatedBy == Guid.Empty)
            CreatedBy = userId;
    }

    void IUserAudited.StampUpdatedBy(Guid userId) => UpdatedBy = userId;
}
