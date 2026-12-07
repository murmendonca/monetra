using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class DuplicateDismissalMap : IEntityTypeConfiguration<DuplicateDismissal>
{
    public void Configure(EntityTypeBuilder<DuplicateDismissal> builder)
    {
        builder.ToTable("duplicate_dismissal");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).UseIdentityByDefaultColumn();
        builder.Property(d => d.Key).IsRequired().HasMaxLength(DuplicateDismissal.KeyMaxLength);
        builder.MapAuditColumns<DuplicateDismissal, int>();

        builder.HasOne<Workspace>().WithMany().HasForeignKey(d => d.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(d => new { d.WorkspaceId, d.Key }).IsUnique();
    }
}
