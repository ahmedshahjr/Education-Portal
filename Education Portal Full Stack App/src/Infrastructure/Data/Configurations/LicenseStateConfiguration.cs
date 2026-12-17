using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class LicenseStateConfiguration : IEntityTypeConfiguration<LicenseState>
{
    public void Configure(EntityTypeBuilder<LicenseState> builder)
    {
        builder.ToTable("LicenseStates");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();
        builder.HasAlternateKey(s => s.PublicId);

        builder.Property(s => s.LastObservedUtc).HasColumnType("timestamp with time zone");

        // One licence state per school.
        builder.HasIndex(s => s.SchoolId).IsUnique();
    }
}
