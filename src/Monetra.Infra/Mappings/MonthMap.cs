using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class MonthMap : IEntityTypeConfiguration<Month>
{
    public void Configure(EntityTypeBuilder<Month> builder)
    {
        builder.ToTable("month", t => t.HasCheckConstraint("ck_month_reference_first_day", "extract(day from reference) = 1"));
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).UseIdentityByDefaultColumn();
        builder.Property(m => m.Reference).IsRequired();
        builder.Ignore(m => m.IsClosed);
        builder.Ignore(m => m.PreviousReference);
        builder.MapAuditColumns<Month, int>();

        builder.HasOne<Workspace>().WithMany().HasForeignKey(m => m.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(m => m.Entries).WithOne(e => e.Month)
            .HasForeignKey(e => e.MonthId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Entries).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(m => m.Notes).WithOne(n => n.Month)
            .HasForeignKey(n => n.MonthId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Notes).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(m => new { m.WorkspaceId, m.Reference }).IsUnique();
    }
}
