namespace Monetra.Domain.Entities;

/// <summary>
/// Entidade que guarda quem criou e quem fez a última alteração. Preenchido automaticamente ao salvar,
/// com o usuário logado (ver UpdateAuditSaveChangesInterceptor), para valer em qualquer caminho de escrita.
/// </summary>
public interface IUserAudited
{
    void StampCreatedBy(Guid userId);
    void StampUpdatedBy(Guid userId);
}
