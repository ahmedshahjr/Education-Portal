using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class LicenseLeaseConfiguration : IEntityTypeConfiguration<LicenseLease>
{
    public void Configure(EntityTypeBuilder<LicenseLease> builder)
    {
        builder.ToTable("LicenseLeases");

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedOnAdd();
        builder.HasAlternateKey(l => l.PublicId);

        builder.Property(l => l.KeyId).HasMaxLength(LicenseLease.KeyIdMaxLength).IsRequired();
        builder.Property(l => l.CountryPackCode).HasMaxLength(LicenseLease.CountryPackCodeMaxLength);
        builder.Property(l => l.EntitledModules).HasMaxLength(LicenseLease.EntitledModulesMaxLength).IsRequired();
        builder.Property(l => l.IssuedUtc).HasColumnType("timestamp with time zone");
        builder.Property(l => l.ExpiresUtc).HasColumnType("timestamp with time zone");

        // The computed Modules view is not stored.
        builder.Ignore(l => l.Modules);

        // Append-only and unique per school: one lease per sequence number, so a replayed number cannot be stored twice.
        builder.HasIndex(l => new { l.SchoolId, l.SequenceNumber }).IsUnique();
    }
}
