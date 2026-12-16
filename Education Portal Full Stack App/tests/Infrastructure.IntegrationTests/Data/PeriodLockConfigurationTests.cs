using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The period lock tables (EDP-6): one lock per campus and section, enforced by the database, and a reason of at most 500
/// characters. The row-level security and the query filters are covered by the functional tests.
/// </summary>
public class PeriodLockConfigurationTests
{
    [Test]
    public void ShouldAllowOneLockPerCampusAndSection()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new PeriodLockConfiguration());

        var entity = builder.Model.FindEntityType(typeof(PeriodLock))!;
        var index = entity.GetIndexes().Single(i => i.Properties.Select(p => p.Name).SequenceEqual([nameof(PeriodLock.SchoolId), nameof(PeriodLock.CampusId), nameof(PeriodLock.Section)]));

        index.IsUnique.ShouldBeTrue();
        entity.FindProperty(nameof(PeriodLock.UnlockReason))!.GetMaxLength().ShouldBe(PeriodLock.ReasonMaxLength);
    }

    [Test]
    public void ShouldKeepTheHistoryWithItsReasonLimit()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new PeriodLockChangeConfiguration());

        var entity = builder.Model.FindEntityType(typeof(PeriodLockChange))!;

        entity.FindProperty(nameof(PeriodLockChange.Reason))!.GetMaxLength().ShouldBe(PeriodLock.ReasonMaxLength);
        entity.FindProperty(nameof(PeriodLockChange.ActorId))!.GetMaxLength().ShouldBe(450);
    }
}
