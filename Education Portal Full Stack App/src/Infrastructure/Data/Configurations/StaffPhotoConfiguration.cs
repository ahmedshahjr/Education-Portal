using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StaffPhotoConfiguration : IEntityTypeConfiguration<StaffPhoto>
{
    public void Configure(EntityTypeBuilder<StaffPhoto> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(p => p.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(p => p.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StaffProfile>().WithMany().HasForeignKey(p => p.StaffProfileId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(p => p.ContentType).IsRequired().HasMaxLength(50);
        builder.Property(p => p.Content).IsRequired();
        builder.Property(p => p.Version).IsRequired().HasMaxLength(StaffPhoto.VersionLength);

        builder.HasIndex(p => p.StaffProfileId).IsUnique();
    }
}
