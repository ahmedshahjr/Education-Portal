using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class CountryPackConfiguration : IEntityTypeConfiguration<CountryPack>
{
    public void Configure(EntityTypeBuilder<CountryPack> builder)
    {
        builder.Property(p => p.Code).IsRequired().HasMaxLength(CountryPack.CodeMaxLength);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(CountryPack.NameMaxLength);
        builder.Property(p => p.Version).IsRequired();
        builder.Property(p => p.IsActive).IsRequired();

        // One row per pack code and version: a binding names (code, version), so a version never changes in place.
        builder.HasIndex(p => new { p.Code, p.Version }).IsUnique();
    }
}
