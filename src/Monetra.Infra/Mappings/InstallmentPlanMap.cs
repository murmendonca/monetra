using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class InstallmentPlanMap : IEntityTypeConfiguration<InstallmentPlan>
{
    public void Configure(EntityTypeBuilder<InstallmentPlan> builder)
    {
        builder.ToTable("installment_plan", t =>
        {
            t.HasCheckConstraint("ck_installment_plan_amount", "installment_amount >= 0");
            t.HasCheckConstraint("ck_installment_plan_total", "total_installments between 1 and 480");
            t.HasCheckConstraint("ck_installment_plan_first", "first_installment_number between 1 and total_installments");
            t.HasCheckConstraint("ck_installment_plan_due_day", "due_day is null or due_day between 1 and 31");
        });
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).UseIdentityByDefaultColumn();
        builder.Property(p => p.Description).IsRequired().HasMaxLength(Entry.DescriptionMaxLength);
        builder.Property(p => p.InstallmentAmount).IsRequired().HasPrecision(14, 2);
        builder.Property(p => p.InstallmentAmounts).HasColumnType("numeric(14,2)[]");
        builder.Ignore(p => p.HasVariableAmounts);
        builder.Property(p => p.Notes).HasMaxLength(Entry.NotesMaxLength);
        builder.Property(p => p.FirstMonth).IsRequired();
        builder.Ignore(p => p.LastMonth);
        builder.MapAuditColumns<InstallmentPlan, int>();

        builder.HasOne<Workspace>().WithMany().HasForeignKey(p => p.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(p => p.Group).WithMany().HasForeignKey(p => p.GroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Profile>().WithMany().HasForeignKey(p => p.CreatedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Card).WithMany().HasForeignKey(p => p.CardId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(p => p.WorkspaceId);
    }
}
