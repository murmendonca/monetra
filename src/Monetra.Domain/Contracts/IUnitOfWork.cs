namespace Monetra.Domain.Contracts;

public interface IUnitOfWork
{
    Task<int> CommitAsync(CancellationToken ct = default);
}
