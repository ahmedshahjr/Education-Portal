using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class PeriodLockConfiguration : IEntityTypeConfiguration<PeriodLock>
{
    public void Configure(EntityTypeBuilder<PeriodLock> builder)
    {
        builder.ToTable("PeriodLocks");

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedOnAdd();
        builder.HasAlternateKey(l => l.PublicId);

        builder.Property(l => l.UnlockReason).HasMaxLength(PeriodLock.ReasonMaxLength);

        // One lock per campus and section: the cutoff is a single value, not a history (the history is PeriodLockChange).
        builder.HasIndex(l => new { l.SchoolId, l.CampusId, l.Section }).IsUnique();
    }
}
