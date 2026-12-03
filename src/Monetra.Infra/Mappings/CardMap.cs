using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class CardMap : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.ToTable("card", t => t.HasCheckConstraint("ck_card_due_day", "due_day between 1 and 31"));
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).UseIdentityByDefaultColumn();
        builder.Property(c => c.Name).IsRequired().HasMaxLength(Card.NameMaxLength);
        builder.Property(c => c.Holder).HasMaxLength(Card.HolderMaxLength);
        builder.Property(c => c.DueDay).IsRequired();
        builder.Property(c => c.ClosingDay);
        builder.Property(c => c.Active).IsRequired().HasDefaultValue(true);
        builder.MapAuditColumns<Card, int>();

        builder.HasOne<Workspace>().WithMany().HasForeignKey(c => c.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(c => c.Group).WithMany().HasForeignKey(c => c.GroupId).OnDelete(DeleteBehavior.Restrict);

        builder.Property<string>("NameNormalized").HasComputedColumnSql("lower(name)", stored: true);
        builder.HasIndex(nameof(Card.WorkspaceId), "NameNormalized").IsUnique();
    }
}
