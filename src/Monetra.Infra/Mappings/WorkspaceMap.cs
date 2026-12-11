using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class WorkspaceMap : IEntityTypeConfiguration<Workspace>
{
    public void Configure(EntityTypeBuilder<Workspace> builder)
    {
        builder.ToTable("workspace");
        builder.HasKey(w => w.Id);
        builder.Property(w => w.Id).UseIdentityByDefaultColumn();
        builder.Property(w => w.Name).IsRequired().HasMaxLength(Workspace.NameMaxLength);
        builder.Property(w => w.OwnerId).IsRequired();
        builder.MapAuditColumns<Workspace, int>();

        builder.HasOne<Profile>().WithMany().HasForeignKey(w => w.OwnerId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(w => w.Members)
            .WithOne(m => m.Workspace)
            .HasForeignKey(m => m.WorkspaceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(w => w.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(w => w.Groups).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(w => w.Categories).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
