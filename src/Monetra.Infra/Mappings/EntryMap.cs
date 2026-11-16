using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class EntryMap : IEntityTypeConfiguration<Entry>
{
    public void Configure(EntityTypeBuilder<Entry> builder)
    {
        builder.ToTable("entry", t =>
        {
            t.HasCheckConstraint("ck_entry_amount", "amount >= 0");
            t.HasCheckConstraint("ck_entry_due_day", "due_day is null or due_day between 1 and 31");
        });
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.Description).IsRequired().HasMaxLength(Entry.DescriptionMaxLength);
        builder.Property(e => e.Amount).IsRequired().HasPrecision(14, 2);
        builder.Property(e => e.Notes).HasMaxLength(Entry.NotesMaxLength);
        builder.Property(e => e.CreatedBy).IsRequired();
        builder.Property(e => e.UpdatedBy).IsRequired();
        builder.Ignore(e => e.IsPaid);
        builder.MapAuditColumns<Entry, int>();

        builder.HasOne<Workspace>().WithMany().HasForeignKey(e => e.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Group).WithMany().HasForeignKey(e => e.GroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Profile>().WithMany().HasForeignKey(e => e.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Profile>().WithMany().HasForeignKey(e => e.UpdatedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.MonthId);
        builder.HasIndex(e => new { e.WorkspaceId, e.GroupId });
    }
}
