using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The status history and the Transfer Certificate table (EDP-30, T-006.3 second part): the reason's length limit, the
/// history's index by student, the Transfer Certificate number's length, and the rule that a number is unique per school.
/// The tenant isolation and the use cases are covered by the functional tests.
/// </summary>
public class StudentStatusConfigurationTests
{
    [Test]
    public void ShouldLimitTheReasonOfAStatusChange()
    {
        var entity = MapStatusChange();

        entity.FindProperty(nameof(StudentStatusChange.Reason))!.GetMaxLength().ShouldBe(StudentStatusChange.ReasonMaxLength);
    }

    [Test]
    public void ShouldIndexTheHistoryByStudent()
    {
        var entity = MapStatusChange();

        entity.GetIndexes().ShouldContain(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(StudentStatusChange.SchoolId), nameof(StudentStatusChange.StudentUserDetailsId), "Created" }));
    }

    [Test]
    public void ShouldKeepTheCertificateNumberUniquePerSchool()
    {
        var entity = MapCertificate();

        entity.FindProperty(nameof(TransferCertificate.Number))!.GetMaxLength().ShouldBe(TransferCertificate.NumberMaxLength);
        var index = entity.GetIndexes().Single(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(TransferCertificate.SchoolId), nameof(TransferCertificate.Number) }));
        index.IsUnique.ShouldBeTrue();
    }

    private static IMutableEntityType MapStatusChange() => Map<StudentStatusChange>(new StudentStatusChangeConfiguration());

    private static IMutableEntityType MapCertificate() => Map<TransferCertificate>(new TransferCertificateConfiguration());

    private static IMutableEntityType Map<T>(IEntityTypeConfiguration<T> configuration) where T : class
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(configuration);
        return builder.Model.FindEntityType(typeof(T))!;
    }
}
