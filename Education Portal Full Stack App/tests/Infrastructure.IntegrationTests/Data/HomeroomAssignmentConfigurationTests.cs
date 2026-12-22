using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The homeroom table (EDP-63): one homeroom teacher per school, campus, class offering and section, and the section length.
/// The visible behaviour (who sees which section, the refusals) is covered by the functional tests.
/// </summary>
public class HomeroomAssignmentConfigurationTests
{
    [Test]
    public void ShouldAllowOneHomeroomTeacherPerSchoolCampusClassAndSection()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new HomeroomAssignmentConfiguration());

        var index = builder.Model.FindEntityType(typeof(HomeroomAssignment))!
            .GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([
                nameof(HomeroomAssignment.SchoolId),
                nameof(HomeroomAssignment.CampusId),
                nameof(HomeroomAssignment.ClassOfferingId),
                nameof(HomeroomAssignment.Section),
            ]));

        index.IsUnique.ShouldBeTrue();
    }

    [Test]
    public void ShouldLimitTheSectionToItsMaximumLength()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new HomeroomAssignmentConfiguration());

        builder.Model.FindEntityType(typeof(HomeroomAssignment))!.FindProperty(nameof(HomeroomAssignment.Section))!
            .GetMaxLength()
            .ShouldBe(HomeroomAssignment.SectionMaxLength);
    }
}
