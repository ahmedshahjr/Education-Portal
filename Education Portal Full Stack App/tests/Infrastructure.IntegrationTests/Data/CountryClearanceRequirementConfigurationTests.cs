using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>The required clearances table (EDP-53): one row per pack, type, track and department, empty values included.</summary>
public class CountryClearanceRequirementConfigurationTests
{
    [Test]
    public void ShouldAllowOneRowPerPackTypeTrackAndDepartment()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new CountryClearanceRequirementConfiguration());
        var entity = builder.Model.FindEntityType(typeof(CountryClearanceRequirement))!;

        var index = entity.GetIndexes().Single();

        index.IsUnique.ShouldBeTrue();
        index.GetAreNullsDistinct().ShouldBe(false);
        index.Properties.Select(p => p.Name).ShouldBe(["PackCode", "Type", "Track", "Department"]);
    }
}
