using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.Property(c => c.Code).IsRequired().HasMaxLength(Country.CodeLength).IsFixedLength();
        builder.Property(c => c.Name).IsRequired().HasMaxLength(Country.NameMaxLength);
        builder.Property(c => c.DefaultLanguage).IsRequired().HasMaxLength(Language.CodeLength);
        builder.Property(c => c.TimeZoneId).IsRequired().HasMaxLength(Country.TimeZoneIdMaxLength);
        builder.Property(c => c.CurrencyCode).IsRequired().HasMaxLength(Country.CurrencyCodeLength).IsFixedLength();

        // A PostgreSQL text[] column; the entity only changes it through Update (ENG-ENTITY).
        builder.PrimitiveCollection(c => c.Languages)
            .HasField("_languages")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired()
            .ElementType(element => element.HasMaxLength(Language.CodeLength));

        builder.Property(c => c.Iso3).HasMaxLength(Country.Iso3Length).IsFixedLength();
        builder.Property(c => c.PhoneCode).HasMaxLength(Country.PhoneCodeMaxLength);
        builder.Property(c => c.NativeName).HasMaxLength(Country.NativeNameMaxLength);

        // Regional settings (Country.SetRegionalSettings).
        builder.Property(c => c.FeeTaxRate).HasPrecision(5, 2);
        builder.Property(c => c.CurrencyDecimals).HasDefaultValue(2);
        builder.Property(c => c.PhonePattern).HasMaxLength(Country.PhonePatternMaxLength);
        builder.Property(c => c.WeekStartDay).HasDefaultValue(DayOfWeek.Monday);

        // Weekend days are a PostgreSQL integer[] of DayOfWeek numbers, read and written through the entity's field.
        builder.PrimitiveCollection(c => c.WeekendDays)
            .HasField("_weekendDays")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired();

        builder.ToTable(t => t.HasCheckConstraint("CK_Countries_CurrencyDecimals", $"\"CurrencyDecimals\" BETWEEN 0 AND {Country.MaxCurrencyDecimals}"));

        builder.HasIndex(c => c.Code).IsUnique();
        builder.HasIndex(c => c.Iso3).IsUnique();
    }
}
