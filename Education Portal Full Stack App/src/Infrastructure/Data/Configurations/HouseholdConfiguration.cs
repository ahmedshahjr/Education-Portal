using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class HouseholdConfiguration : IEntityTypeConfiguration<Household>
{
    public void Configure(EntityTypeBuilder<Household> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(h => h.SchoolId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(h => h.Code).IsRequired().HasMaxLength(Household.CodeMaxLength);

        // A household code is unique within its school (another school may use the same code).
        builder.HasIndex(h => new { h.SchoolId, h.Code }).IsUnique();
    }
}
