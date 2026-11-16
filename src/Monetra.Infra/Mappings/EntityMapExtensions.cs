using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

internal static class EntityMapExtensions
{
    public static void MapAuditColumns<TEntity, TId>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : Entity<TId>
    {
        builder.Property(e => e.CreatedAt).IsRequired().HasDefaultValueSql("now()");
        builder.Property(e => e.UpdatedAt).IsRequired().HasDefaultValueSql("now()");
    }
}
