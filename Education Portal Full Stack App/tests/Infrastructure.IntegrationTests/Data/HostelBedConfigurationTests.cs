using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The bed and warden tables (EDP-72): a student holds one open bed (a filtered unique index on open beds only), and a
/// person wardens a building once. The behaviour around them is covered by the functional tests.
/// </summary>
public class HostelBedConfigurationTests
{
    [Test]
    public void ShouldAllowOnlyOneOpenBedPerStudent()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new HostelBedAllocationConfiguration());

        var index = builder.Model.FindEntityType(typeof(HostelBedAllocation))!
            .GetIndexes()
            .Single(i => i.GetFilter() is not null);

        index.IsUnique.ShouldBeTrue();
        index.GetFilter().ShouldBe("\"EndedOn\" IS NULL");
        index.Properties.Select(p => p.Name).ShouldBe([nameof(HostelBedAllocation.StudentUserDetailsId)]);
    }

    [Test]
    public void ShouldAllowOnePersonPerBuildingAsWarden()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new HostelBuildingWardenConfiguration());

        var index = builder.Model.FindEntityType(typeof(HostelBuildingWarden))!
            .GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([
                nameof(HostelBuildingWarden.SchoolId),
                nameof(HostelBuildingWarden.BuildingId),
                nameof(HostelBuildingWarden.UserDetailsId),
            ]));

        index.IsUnique.ShouldBeTrue();
    }
}
