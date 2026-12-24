using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The substitute assignment table (EDP-60): the cancel reason's length limit, one covering substitute per lesson and day
/// (a unique index that only covers active rows), and the index by substitute. The tenant isolation and the use cases are
/// covered by the functional tests.
/// </summary>
public class SubstituteAssignmentConfigurationTests
{
    [Test]
    public void ShouldLimitTheCancelReason()
    {
        var entity = Map();

        entity.FindProperty(nameof(SubstituteAssignment.CancelReason))!.GetMaxLength().ShouldBe(SubstituteAssignment.CancelReasonMaxLength);
    }

    [Test]
    public void ShouldAllowOneActiveCoverPerLessonAndDay()
    {
        var index = Map().GetIndexes().Single(i => i.Properties.Select(p => p.Name).SequenceEqual(
            new[] { nameof(SubstituteAssignment.SchoolId), nameof(SubstituteAssignment.TimetableSlotId), nameof(SubstituteAssignment.Date) }));

        index.IsUnique.ShouldBeTrue();
        index.GetFilter().ShouldBe($"\"Status\" = {(int)SubstitutionStatus.Covered}");
    }

    [Test]
    public void ShouldIndexTheCoversOfASubstituteByDay()
    {
        Map().GetIndexes().ShouldContain(i => i.Properties.Select(p => p.Name).SequenceEqual(
            new[] { nameof(SubstituteAssignment.SchoolId), nameof(SubstituteAssignment.SubstituteUserDetailsId), nameof(SubstituteAssignment.Date) }));
    }

    private static IMutableEntityType Map()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new SubstituteAssignmentConfiguration());
        return builder.Model.FindEntityType(typeof(SubstituteAssignment))!;
    }
}
