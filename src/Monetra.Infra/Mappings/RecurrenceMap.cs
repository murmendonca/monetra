using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class RecurrenceMap : IEntityTypeConfiguration<Recurrence>
{
    public void Configure(EntityTypeBuilder<Recurrence> builder)
    {
        builder.ToTable("recurrence", t =>
        {
            t.HasCheckConstraint("ck_recurrence_amount", "amount >= 0");
            t.HasCheckConstraint("ck_recurrence_due_day", "due_day is null or due_day between 1 and 31");
        });
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).UseIdentityByDefaultColumn();
        builder.Property(r => r.Description).IsRequired().HasMaxLength(Entry.DescriptionMaxLength);
        builder.Property(r => r.Amount).IsRequired().HasPrecision(14, 2);
        builder.Property(r => r.Notes).HasMaxLength(Entry.NotesMaxLength);
        builder.Property(r => r.StartMonth).IsRequired();
        builder.MapAuditColumns<Recurrence, int>();

        builder.HasOne<Workspace>().WithMany().HasForeignKey(r => r.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(r => r.CategoryId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(r => r.Group).WithMany().HasForeignKey(r => r.GroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Profile>().WithMany().HasForeignKey(r => r.CreatedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.WorkspaceId);
    }
}
