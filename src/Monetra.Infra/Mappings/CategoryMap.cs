using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class CategoryMap : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("category");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).UseIdentityByDefaultColumn();
        builder.Property(c => c.Name).IsRequired().HasMaxLength(Category.NameMaxLength);
        builder.Property(c => c.Active).IsRequired().HasDefaultValue(true);
        builder.MapAuditColumns<Category, int>();

        builder.HasOne<Workspace>().WithMany(w => w.Categories).HasForeignKey(c => c.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property<string>("NameNormalized").HasComputedColumnSql("lower(name)", stored: true);
        builder.HasIndex(nameof(Category.WorkspaceId), "NameNormalized").IsUnique();
    }
}
