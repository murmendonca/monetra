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
            t.HasCheckConstraint("ck_entry_installment", "installment_plan_id is null or installment_number is not null");
        });
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.Description).IsRequired().HasMaxLength(Entry.DescriptionMaxLength);
        builder.Property(e => e.Amount).IsRequired().HasPrecision(14, 2);
        builder.Property(e => e.Notes).HasMaxLength(Entry.NotesMaxLength);
        builder.Property(e => e.CreatedBy).IsRequired();
        builder.Property(e => e.UpdatedBy).IsRequired();
        builder.Ignore(e => e.IsPaid);
        builder.Ignore(e => e.IsGenerated);
        builder.Ignore(e => e.IsCardBill);
        builder.Ignore(e => e.HasPurchases);
        builder.Ignore(e => e.PurchasesTotal);
        builder.Ignore(e => e.UndetailedAmount);
        builder.Property(e => e.DeclaredAmount).HasPrecision(14, 2);
        builder.MapAuditColumns<Entry, int>();

        builder.HasOne<Workspace>().WithMany().HasForeignKey(e => e.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.Group).WithMany().HasForeignKey(e => e.GroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Profile>().WithMany().HasForeignKey(e => e.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Profile>().WithMany().HasForeignKey(e => e.UpdatedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Recurrence).WithMany().HasForeignKey(e => e.RecurrenceId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.InstallmentPlan).WithMany().HasForeignKey(e => e.InstallmentPlanId).OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Card).WithMany().HasForeignKey(e => e.CardId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(e => e.Purchases).WithOne(p => p.Entry).HasForeignKey(p => p.EntryId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Purchases).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(e => e.MonthId);
        // Uma fatura por cartão por mês.
        builder.HasIndex(e => new { e.MonthId, e.CardId }).IsUnique().HasFilter("card_id is not null");
        // Impede lançar a mesma recorrência ou a mesma parcela duas vezes.
        builder.HasIndex(e => new { e.MonthId, e.RecurrenceId }).IsUnique().HasFilter("recurrence_id is not null");
        builder.HasIndex(e => new { e.InstallmentPlanId, e.InstallmentNumber }).IsUnique().HasFilter("installment_plan_id is not null");
        builder.HasIndex(e => new { e.WorkspaceId, e.GroupId });
    }
}
