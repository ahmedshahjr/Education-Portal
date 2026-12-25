using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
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

    [Test]
    public void ShouldGuardTheRosterWithAConcurrencyTokenSoTheLastSeatIsTakenOnce()
    {
        var entity = MapClub();

        entity.FindProperty(nameof(Club.RosterVersion))!.IsConcurrencyToken.ShouldBeTrue();
    }

    [Test]
    public void ShouldNotLetTheSeatsFallBelowTheRoster()
    {
        var club = Club.Create(1, 1, "Chess", null, 4);

        Should.Throw<ArgumentOutOfRangeException>(() => club.Update("Chess", null, ClubCategory.Academic, null, 1, currentMembers: 2));
    }

    [Test]
    public void ShouldKeepAnInactiveClubWithoutNewMembersUntilItIsActivated()
    {
        var club = Club.Create(1, 1, "Chess", null, 4);

        club.AcceptsMembers.ShouldBeTrue();
        club.Deactivate();
        club.AcceptsMembers.ShouldBeFalse();
        club.Activate();
        club.AcceptsMembers.ShouldBeTrue();
    }

    [Test]
    public void ShouldDefaultAClubToOtherAndStoreItsCategoryAndSchedule()
    {
        var plain = Club.Create(1, 1, "Chess", null, 4);
        var sports = Club.Create(1, 1, "Football", null, 4, ClubCategory.Sports, " Mon and Wed, 4pm ");

        plain.Category.ShouldBe(ClubCategory.Other);
        plain.Schedule.ShouldBeNull();
        sports.Category.ShouldBe(ClubCategory.Sports);
        sports.Schedule.ShouldBe("Mon and Wed, 4pm");
    }

    private static IMutableEntityType MapClub()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new ClubConfiguration());
        return builder.Model.FindEntityType(typeof(Club))!;
    }
}
