using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The section tables (EDP-30, EDP-33): a section name is used once per class offering in a school, and a teacher is assigned
/// to a section once. The visible behaviour (another school's offering is a 404, a non-teacher is refused) is covered by the
/// functional tests.
/// </summary>
public class SectionConfigurationTests
{
    [Test]
    public void ShouldAllowOneSectionNamePerSchoolAndClassOffering()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new SectionConfiguration());

        var index = builder.Model.FindEntityType(typeof(Section))!
            .GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([
                nameof(Section.SchoolId),
                nameof(Section.ClassOfferingId),
                nameof(Section.Name),
            ]));

        index.IsUnique.ShouldBeTrue();
    }

    [Test]
    public void ShouldLimitTheSectionNameToItsMaximumLength()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new SectionConfiguration());

        builder.Model.FindEntityType(typeof(Section))!.FindProperty(nameof(Section.Name))!
            .GetMaxLength()
            .ShouldBe(Section.NameMaxLength);
    }

    [Test]
    public void ShouldAssignATeacherToASectionOnce()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new TeacherSectionAssignmentConfiguration());

        var index = builder.Model.FindEntityType(typeof(TeacherSectionAssignment))!
            .GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([
                nameof(TeacherSectionAssignment.SchoolId),
                nameof(TeacherSectionAssignment.SectionId),
                nameof(TeacherSectionAssignment.TeacherUserDetailsId),
            ]));

        index.IsUnique.ShouldBeTrue();
    }
}
