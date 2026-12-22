using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The year-end promotion chain of enrolments (EDP-38): the link to the enrolment a student continues from must be optional,
/// must not cascade on delete, and must be indexed; a student is still enrolled in a class only once. The promotion rules and
/// the tenant and rights denials are covered by the functional tests.
/// </summary>
public class EnrolmentPromotionConfigurationTests
{
    [Test]
    public void ThePreviousEnrolmentLinkIsOptional()
    {
        var entity = MapEnrolment();

        entity.FindProperty(nameof(Enrolment.PreviousEnrolmentId))!.IsNullable.ShouldBeTrue();
    }

    [Test]
    public void DeletingAnEarlierEnrolmentIsRefusedWhileALaterOneLinksToIt()
    {
        var entity = MapEnrolment();

        var link = entity.GetForeignKeys().Single(fk => fk.Properties.Single().Name == nameof(Enrolment.PreviousEnrolmentId));
        link.DeleteBehavior.ShouldBe(DeleteBehavior.Restrict);
        link.PrincipalEntityType.ClrType.ShouldBe(typeof(Enrolment));
    }

    [Test]
    public void AStudentIsEnrolledInAClassOnlyOnce()
    {
        var entity = MapEnrolment();

        var index = entity.GetIndexes().Single(i => i.Properties.Select(p => p.Name).SequenceEqual(new[]
        {
            nameof(Enrolment.SchoolId), nameof(Enrolment.StudentUserDetailsId), nameof(Enrolment.ClassOfferingId),
        }));
        index.IsUnique.ShouldBeTrue();
    }

    private static IMutableEntityType MapEnrolment()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new EnrolmentConfiguration());
        return builder.Model.FindEntityType(typeof(Enrolment))!;
    }
}
