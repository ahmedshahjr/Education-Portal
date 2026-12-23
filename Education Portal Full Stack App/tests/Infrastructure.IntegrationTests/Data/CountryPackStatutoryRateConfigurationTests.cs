using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The statutory payroll rate table (EDP-59): the database rules that back the domain rules, namely one rate per pack and
/// deduction, a rate from 0 to 100 and the precision of the percentage. The functional tests cover the use cases.
/// </summary>
public class CountryPackStatutoryRateConfigurationTests
{
    [Test]
    public void ShouldAllowOneRatePerPackAndDeductionInTheDatabase()
    {
        var entity = MapRate();

        var index = entity.GetIndexes().Single(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CountryPackStatutoryRate.PackCode), nameof(CountryPackStatutoryRate.Code) }));
        index.IsUnique.ShouldBeTrue();
    }

    [Test]
    public void ShouldRejectARateOutsideZeroToOneHundredInTheDatabase()
    {
        var entity = MapRate();

        entity.GetCheckConstraints().ShouldContain(c => c.Name == "CK_CountryPackStatutoryRates_RatePercent");
    }

    [Test]
    public void ShouldKeepTheRateToThePrecisionTheDomainUses()
    {
        var rate = MapRate().FindProperty(nameof(CountryPackStatutoryRate.RatePercent))!;

        rate.GetPrecision().ShouldBe(6);
        rate.GetScale().ShouldBe(4);
        rate.IsNullable.ShouldBeFalse();
    }

    private static IMutableEntityType MapRate()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new CountryPackStatutoryRateConfiguration());
        return builder.Model.FindEntityType(typeof(CountryPackStatutoryRate))!;
    }
}
