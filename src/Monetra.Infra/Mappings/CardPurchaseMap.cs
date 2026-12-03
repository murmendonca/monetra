using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class CardPurchaseMap : IEntityTypeConfiguration<CardPurchase>
{
    public void Configure(EntityTypeBuilder<CardPurchase> builder)
    {
        builder.ToTable("card_purchase", t => t.HasCheckConstraint("ck_card_purchase_amount", "amount > 0"));
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).UseIdentityByDefaultColumn();
        builder.Property(p => p.Description).IsRequired().HasMaxLength(Entry.DescriptionMaxLength);
        builder.Property(p => p.Amount).IsRequired().HasPrecision(14, 2);
        builder.MapAuditColumns<CardPurchase, int>();

        builder.HasOne<Workspace>().WithMany().HasForeignKey(p => p.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(p => p.InstallmentPlan).WithMany().HasForeignKey(p => p.InstallmentPlanId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Profile>().WithMany().HasForeignKey(p => p.CreatedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => p.EntryId);
        builder.HasIndex(p => new { p.InstallmentPlanId, p.InstallmentNumber }).IsUnique().HasFilter("installment_plan_id is not null");
    }
}
