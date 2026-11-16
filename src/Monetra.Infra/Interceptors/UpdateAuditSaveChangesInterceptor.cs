using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Interceptors;

/// <summary>Atualiza updated_at de toda entidade alterada.</summary>
public class UpdateAuditSaveChangesInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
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

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State != EntityState.Modified)
                continue;

            switch (entry.Entity)
            {
                case Entity<int> e: e.MarkUpdated(now); break;
                case Entity<Guid> e: e.MarkUpdated(now); break;
            }
        }
    }
}
