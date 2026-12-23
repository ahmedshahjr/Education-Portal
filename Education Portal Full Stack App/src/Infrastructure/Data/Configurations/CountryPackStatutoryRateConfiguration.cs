using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class CountryPackStatutoryRateConfiguration : IEntityTypeConfiguration<CountryPackStatutoryRate>
{
    public void Configure(EntityTypeBuilder<CountryPackStatutoryRate> builder)
    {
        builder.Property(r => r.PackCode).IsRequired().HasMaxLength(CountryPack.CodeMaxLength);
        builder.Property(r => r.Code).IsRequired().HasMaxLength(CountryPackStatutoryRate.CodeMaxLength);
        builder.Property(r => r.Name).IsRequired().HasMaxLength(CountryPackStatutoryRate.NameMaxLength);
        builder.Property(r => r.RatePercent).HasPrecision(6, 4).IsRequired();
        builder.Property(r => r.IsActive).IsRequired();

        // One rate per pack and deduction: a rate is changed by deactivating it and adding a new one, never by editing history.
        builder.HasIndex(r => new { r.PackCode, r.Code }).IsUnique();
        builder.ToTable(t => t.HasCheckConstraint("CK_CountryPackStatutoryRates_RatePercent", "\"RatePercent\" >= 0 AND \"RatePercent\" <= 100"));
    }
}
