using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class MonthNoteMap : IEntityTypeConfiguration<MonthNote>
{
    public void Configure(EntityTypeBuilder<MonthNote> builder)
    {
        builder.ToTable("month_note");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).UseIdentityByDefaultColumn();
        builder.Property(n => n.Title).HasMaxLength(MonthNote.TitleMaxLength);
        builder.Property(n => n.Content).IsRequired().HasMaxLength(MonthNote.ContentMaxLength);
        builder.Property(n => n.CreatedBy).IsRequired();
        builder.Property(n => n.UpdatedBy).IsRequired();
        builder.MapAuditColumns<MonthNote, int>();

        builder.HasOne<Profile>().WithMany().HasForeignKey(n => n.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Profile>().WithMany().HasForeignKey(n => n.UpdatedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(n => n.MonthId);
    }
}
