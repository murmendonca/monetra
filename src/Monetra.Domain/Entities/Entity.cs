namespace Monetra.Domain.Entities;

public abstract class Entity<TId>
{
    public TId Id { get; protected set; } = default!;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public void MarkUpdated(DateTime utcNow) => UpdatedAt = utcNow;
}
