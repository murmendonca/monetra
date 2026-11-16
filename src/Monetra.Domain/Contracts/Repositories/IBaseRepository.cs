using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface IBaseRepository<TEntity, in TId> where TEntity : Entity<TId>
{
    Task AddAsync(TEntity entity, CancellationToken ct = default);

    void Remove(TEntity entity);

    Task<TEntity?> GetByIdAsync(TId id, CancellationToken ct = default);
}
