using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The hostel tables (EDP-72 slice 1): a building name is unique per school and campus, a room number per building, and the
/// lengths match the entities. The visible behaviour and the refusals are covered by the functional tests.
/// </summary>
public class HostelConfigurationTests
{
    [Test]
    public void ShouldAllowOneBuildingNamePerSchoolAndCampus()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new HostelBuildingConfiguration());

        var index = builder.Model.FindEntityType(typeof(HostelBuilding))!
            .GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([
                nameof(HostelBuilding.SchoolId),
                nameof(HostelBuilding.CampusId),
                nameof(HostelBuilding.Name),
            ]));

        index.IsUnique.ShouldBeTrue();
    }

    [Test]
    public void ShouldAllowOneRoomNumberPerBuilding()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new HostelRoomConfiguration());

        var index = builder.Model.FindEntityType(typeof(HostelRoom))!
            .GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([
                nameof(HostelRoom.SchoolId),
                nameof(HostelRoom.BuildingId),
                nameof(HostelRoom.RoomNumber),
            ]));

        index.IsUnique.ShouldBeTrue();
    }

    [Test]
    public void ShouldLimitNamesAndRoomNumbersToTheirMaximumLength()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new HostelBuildingConfiguration());
        builder.ApplyConfiguration(new HostelRoomConfiguration());

        builder.Model.FindEntityType(typeof(HostelBuilding))!.FindProperty(nameof(HostelBuilding.Name))!
            .GetMaxLength().ShouldBe(HostelBuilding.NameMaxLength);
        builder.Model.FindEntityType(typeof(HostelRoom))!.FindProperty(nameof(HostelRoom.RoomNumber))!
            .GetMaxLength().ShouldBe(HostelRoom.RoomNumberMaxLength);
    }
}
