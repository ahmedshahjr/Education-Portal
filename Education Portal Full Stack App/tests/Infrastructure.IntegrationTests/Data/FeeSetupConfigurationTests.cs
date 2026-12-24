using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The fee setup tables (EDP-39 fee heads and grade schedules, EDP-40 concessions): the length limits, the money precision,
/// the unique keys that stop a fee head code or a grade schedule line being repeated, and the concession reason. The tenant
/// isolation and the use cases are covered by the functional tests.
/// </summary>
public class FeeSetupConfigurationTests
{
    [Test]
    public void ShouldLimitTheFeeHeadCodeAndNameAsTheDomainDoes()
    {
        var entity = MapEntity<FeeHead>(new FeeHeadConfiguration());

        entity.FindProperty(nameof(FeeHead.Code))!.GetMaxLength().ShouldBe(FeeHead.CodeMaxLength);
        entity.FindProperty(nameof(FeeHead.Name))!.GetMaxLength().ShouldBe(FeeHead.NameMaxLength);
    }

    [Test]
    public void ShouldKeepFeeHeadCodesUniquePerSchool()
    {
        var entity = MapEntity<FeeHead>(new FeeHeadConfiguration());

        entity.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(FeeHead.SchoolId), nameof(FeeHead.Code) }));
    }

    [Test]
    public void ShouldKeepOneFeeScheduleLinePerGradeAndFeeHeadPerCampusAndYear()
    {
        var entity = MapEntity<FeeSchedule>(new FeeScheduleConfiguration());

        entity.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[]
        {
            nameof(FeeSchedule.SchoolId),
            nameof(FeeSchedule.CampusId),
            nameof(FeeSchedule.AcademicYear),
            nameof(FeeSchedule.Level),
            nameof(FeeSchedule.FeeHeadId),
        }));
    }

    [Test]
    public void ShouldStoreFeeScheduleMoneyWithFourDecimalsAndTheAcademicYearLimit()
    {
        var entity = MapEntity<FeeSchedule>(new FeeScheduleConfiguration());

        entity.FindProperty(nameof(FeeSchedule.AcademicYear))!.GetMaxLength().ShouldBe(FeeSchedule.AcademicYearMaxLength);
        entity.FindProperty(nameof(FeeSchedule.Amount))!.GetPrecision().ShouldBe(18);
        entity.FindProperty(nameof(FeeSchedule.Amount))!.GetScale().ShouldBe(4);
    }

    [Test]
    public void ShouldStoreConcessionValueWithFourDecimalsAndTheReasonLimit()
    {
        var entity = MapEntity<FeeConcession>(new FeeConcessionConfiguration());

        entity.FindProperty(nameof(FeeConcession.Value))!.GetPrecision().ShouldBe(18);
        entity.FindProperty(nameof(FeeConcession.Value))!.GetScale().ShouldBe(4);
        entity.FindProperty(nameof(FeeConcession.Reason))!.GetMaxLength().ShouldBe(FeeConcession.ReasonMaxLength);
    }

    [Test]
    public void ShouldNameAFeeHeadOnAConcessionOnlyOnce()
    {
        var entity = MapEntity<FeeConcessionFeeHead>(new FeeConcessionFeeHeadConfiguration());

        entity.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(FeeConcessionFeeHead.FeeConcessionId), nameof(FeeConcessionFeeHead.FeeHeadId) }));
    }

    [Test]
    public void ShouldDeleteTheFeeHeadsOfAConcessionWithTheConcession()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new FeeConcessionConfiguration());
        builder.ApplyConfiguration(new FeeConcessionFeeHeadConfiguration());
        var foreignKey = builder.Model.FindEntityType(typeof(FeeConcessionFeeHead))!.GetForeignKeys()
            .Single(f => f.PrincipalEntityType.ClrType == typeof(FeeConcession));

        foreignKey.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
    }

    private static IMutableEntityType MapEntity<T>(IEntityTypeConfiguration<T> configuration) where T : class
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(configuration);
        return builder.Model.FindEntityType(typeof(T))!;
    }
}
