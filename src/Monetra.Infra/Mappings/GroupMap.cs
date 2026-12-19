using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class GroupMap : IEntityTypeConfiguration<Group>
{
    public void Configure(EntityTypeBuilder<Group> builder)
    {
        builder.ToTable("entry_group", t => t.HasCheckConstraint("ck_entry_group_kind", "kind in (1, 2, 3)"));
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).UseIdentityByDefaultColumn();
        builder.Property(g => g.Name).IsRequired().HasMaxLength(Group.NameMaxLength);
        builder.Property(g => g.Kind).IsRequired();
        builder.Property(g => g.SortOrder).IsRequired();
        builder.Property(g => g.Active).IsRequired().HasDefaultValue(true);
        builder.MapAuditColumns<Group, int>();

        builder.HasOne(g => g.Workspace).WithMany(w => w.Groups)
            .HasForeignKey(g => g.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property<string>("NameNormalized").HasComputedColumnSql("lower(name)", stored: true);
        builder.HasIndex(nameof(Group.WorkspaceId), "NameNormalized").IsUnique();
    }
}
