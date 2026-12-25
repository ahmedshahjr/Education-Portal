using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The seat capacity of a club (EDP-62): a required integer column, so a club always has a limit to check the roster against.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class ClubSeatCapacityConfigurationTests
{
    [Test]
    public void ShouldStoreTheSeatCapacityAsARequiredColumn()
    {
        var entity = MapClub();

        entity.FindProperty(nameof(Club.SeatCapacity))!.IsNullable.ShouldBeFalse();
    }

    [Test]
    public void ShouldRefuseAClubWithNoSeatsWhenItIsCreated()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Club.Create(1, 1, "Chess", null, 0));
    }

    [Test]
    public void ShouldFillTheRosterOnlyUpToTheSeatCapacity()
    {
        var club = Club.Create(1, 1, "Chess", null, 2);

        club.HasRoomFor(0).ShouldBeTrue();
        club.HasRoomFor(1).ShouldBeTrue();
        club.HasRoomFor(2).ShouldBeFalse();
    }

    private static IMutableEntityType MapClub()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new ClubConfiguration());
        return builder.Model.FindEntityType(typeof(Club))!;
    }
}
