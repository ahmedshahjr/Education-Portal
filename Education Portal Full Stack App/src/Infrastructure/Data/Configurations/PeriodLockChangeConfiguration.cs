using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class PeriodLockChangeConfiguration : IEntityTypeConfiguration<PeriodLockChange>
{
    public void Configure(EntityTypeBuilder<PeriodLockChange> builder)
    {
        builder.ToTable("PeriodLockChanges");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedOnAdd();
        builder.HasAlternateKey(c => c.PublicId);

        builder.Property(c => c.Reason).HasMaxLength(PeriodLock.ReasonMaxLength);
        builder.Property(c => c.ActorId).HasMaxLength(450);
        builder.Property(c => c.At).IsRequired();

        builder.HasIndex(c => new { c.SchoolId, c.CampusId, c.Section, c.At });
    }
}
