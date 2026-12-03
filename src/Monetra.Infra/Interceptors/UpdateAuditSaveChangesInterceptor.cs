using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Interceptors;

/// <summary>
/// Atualiza updated_at de toda entidade alterada e, nas que guardam autoria (IUserAudited), quem criou e quem alterou.
/// Fora de uma requisição (tarefas em segundo plano, importador) não há usuário: a autoria fica como estava.
/// </summary>
public class UpdateAuditSaveChangesInterceptor(TimeProvider timeProvider, ICurrentUserService? currentUser = null) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Touch(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Touch(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    private void Touch(DbContext? context)
    {
        if (context is null)
            return;

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var userId = CurrentUserId();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
                continue;

            if (entry.State == EntityState.Modified)
            {
                switch (entry.Entity)
                {
                    case Entity<int> e: e.MarkUpdated(now); break;
                    case Entity<Guid> e: e.MarkUpdated(now); break;
                }
            }

            if (userId is Guid user && entry.Entity is IUserAudited audited)
            {
                if (entry.State == EntityState.Added)
                    audited.StampCreatedBy(user);
                audited.StampUpdatedBy(user);
            }
        }
    }

    private Guid? CurrentUserId()
    {
        if (currentUser is null)
            return null;

        try
        {
            return currentUser.UserId;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
