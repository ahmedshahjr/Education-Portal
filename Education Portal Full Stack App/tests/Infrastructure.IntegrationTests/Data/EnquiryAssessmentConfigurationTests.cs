using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The enquiry assessment table (EDP-28): the index the school's enquiry reads by, the database rules that the maximum marks are
/// positive and the score lies between zero and them, and the precision of the marks. The use cases are covered by the functional
/// tests; the row-level security of the table is covered by TenantRowLevelSecurityTests.
/// </summary>
public class EnquiryAssessmentConfigurationTests
{
    [Test]
    public void ShouldIndexTheAssessmentsOfAnEnquiryBySchool()
    {
        var entity = MapAssessment();

        var expected = new[] { nameof(EnquiryAssessment.SchoolId), nameof(EnquiryAssessment.EnquiryId) };
        entity.GetIndexes().ShouldContain(i => i.Properties.Select(p => p.Name).SequenceEqual(expected));
    }

    [Test]
    public void ShouldKeepTheScoreBetweenZeroAndTheMaximumMarksInTheDatabase()
    {
        var entity = MapAssessment();

        entity.GetCheckConstraints().ShouldContain(c => c.Name == "CK_EnquiryAssessments_ScoreInRange");
        entity.GetCheckConstraints().ShouldContain(c => c.Name == "CK_EnquiryAssessments_MaxMarksPositive");
    }

    [Test]
    public void ShouldStoreMarksWithTwoDecimalPlaces()
    {
        var entity = MapAssessment();

        entity.FindProperty(nameof(EnquiryAssessment.MaxMarks))!.GetPrecision().ShouldBe(9);
        entity.FindProperty(nameof(EnquiryAssessment.MaxMarks))!.GetScale().ShouldBe(2);
        entity.FindProperty(nameof(EnquiryAssessment.Score))!.IsNullable.ShouldBeTrue();
    }

    [Test]
    public void ShouldLimitTheInterviewerRemarks()
    {
        var entity = MapAssessment();

        entity.FindProperty(nameof(EnquiryAssessment.InterviewerRemarks))!.GetMaxLength().ShouldBe(EnquiryAssessment.RemarksMaxLength);
    }

    private static IMutableEntityType MapAssessment()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new EnquiryAssessmentConfiguration());
        return builder.Model.FindEntityType(typeof(EnquiryAssessment))!;
    }
}
