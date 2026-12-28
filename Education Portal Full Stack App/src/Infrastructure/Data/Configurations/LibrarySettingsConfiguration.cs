using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

/// <summary>One row of circulation rules per school (EDP-20).</summary>
public class LibrarySettingsConfiguration : IEntityTypeConfiguration<LibrarySettings>
{
    public void Configure(EntityTypeBuilder<LibrarySettings> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(s => s.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(s => s.SchoolId).IsUnique();

        builder.Property(s => s.DailyFine).HasPrecision(12, 2);
        builder.Property(s => s.FineCap).HasPrecision(12, 2);
    }
}
