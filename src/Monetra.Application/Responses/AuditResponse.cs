namespace Monetra.Application.Responses;

/// <summary>Quem criou e quem fez a última alteração, e quando. Os ids são de usuários (o front troca pelo nome do membro).</summary>
public record AuditResponse(Guid? CreatedBy, DateTime CreatedAt, Guid? UpdatedBy, DateTime UpdatedAt)
{
    private static Guid? OrNull(Guid id) => id == Guid.Empty ? null : id;

    public static AuditResponse Of(Guid createdBy, DateTime createdAt, Guid updatedBy, DateTime updatedAt) =>
        new(OrNull(createdBy), createdAt, OrNull(updatedBy), updatedAt);

    public static AuditResponse Of(Guid? createdBy, DateTime createdAt, Guid? updatedBy, DateTime updatedAt) =>
        new(createdBy, createdAt, updatedBy, updatedAt);
}
