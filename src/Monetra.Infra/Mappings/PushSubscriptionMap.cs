using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class PushSubscriptionMap : IEntityTypeConfiguration<PushSubscription>
{
    public void Configure(EntityTypeBuilder<PushSubscription> builder)
    {
        builder.ToTable("push_subscription");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).UseIdentityByDefaultColumn();
        builder.Property(s => s.Endpoint).IsRequired().HasMaxLength(PushSubscription.EndpointMaxLength);
        builder.Property(s => s.P256dh).IsRequired().HasMaxLength(PushSubscription.KeyMaxLength);
        builder.Property(s => s.Auth).IsRequired().HasMaxLength(PushSubscription.KeyMaxLength);
        builder.MapAuditColumns<PushSubscription, int>();

        builder.HasOne<Profile>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(s => s.Endpoint).IsUnique();
    }
}
