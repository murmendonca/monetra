using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Mappings;

public class ProfileMap : IEntityTypeConfiguration<Profile>
{
    public void Configure(EntityTypeBuilder<Profile> builder)
    {
        builder.ToTable("profile");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Email).IsRequired().HasMaxLength(320);
        builder.Property(p => p.DisplayName).IsRequired().HasMaxLength(120);
        builder.MapAuditColumns<Profile, Guid>();

        builder.HasIndex(p => p.Email);
    }
}
