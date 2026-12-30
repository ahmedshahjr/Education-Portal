using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class CountryClearanceRequirementConfiguration : IEntityTypeConfiguration<CountryClearanceRequirement>
{
    public void Configure(EntityTypeBuilder<CountryClearanceRequirement> builder)
    {
        builder.Property(r => r.PackCode).IsRequired().HasMaxLength(CountryPack.CodeMaxLength);

        // One row per pack, type, track and department; an empty track or department is a value too, not "unknown".
        builder.HasIndex(r => new { r.PackCode, r.Type, r.Track, r.Department }).IsUnique().AreNullsDistinct(false);
    }
}
