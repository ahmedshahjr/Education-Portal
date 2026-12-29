using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StaffIbanChangeConfiguration : IEntityTypeConfiguration<StaffIbanChange>
{
    public void Configure(EntityTypeBuilder<StaffIbanChange> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(c => c.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(c => c.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StaffProfile>().WithMany().HasForeignKey(c => c.StaffProfileId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(c => c.IbanEncrypted).IsRequired().HasMaxLength(StaffProfile.EncryptedValueMaxLength);
        builder.Property(c => c.IbanLast4).IsRequired().HasMaxLength(4);
        builder.Property(c => c.IbanBlindIndex).IsRequired().HasMaxLength(StaffProfile.BlindIndexLength);
        builder.Property(c => c.DecidedBy).HasMaxLength(450);

        // One pending request per staff member.
        builder.HasIndex(c => c.StaffProfileId).IsUnique().HasFilter($"\"Status\" = {(int)Domain.Enums.IbanChangeStatus.Pending}");
    }
}
