using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The assignment table (EDP-61): its text limits and the index that reads one course's assignments in order. The row-level
/// security and the publish and list behaviour are covered by the functional tests.
/// </summary>
public class AssignmentConfigurationTests
{
    [Test]
    public void ShouldLimitTheTitleAndTheInstructions()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new AssignmentConfiguration());
        var entity = builder.Model.FindEntityType(typeof(Assignment))!;

        entity.FindProperty(nameof(Assignment.Title))!.GetMaxLength().ShouldBe(Assignment.TitleMaxLength);
        entity.FindProperty(nameof(Assignment.Instructions))!.GetMaxLength().ShouldBe(Assignment.InstructionsMaxLength);
    }

    [Test]
    public void ShouldIndexOneCourseAssignmentsByPublishTime()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new AssignmentConfiguration());

        var index = builder.Model.FindEntityType(typeof(Assignment))!
            .GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([
                nameof(Assignment.SchoolId),
                nameof(Assignment.CourseId),
                nameof(Assignment.PublishedAt),
            ]));

        index.IsUnique.ShouldBeFalse();
    }
}
