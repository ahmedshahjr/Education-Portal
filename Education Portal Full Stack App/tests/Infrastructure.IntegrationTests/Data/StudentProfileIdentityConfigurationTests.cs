using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// A student's copy of the identity number carries the same verification as the person's (EDP-27): who verified it and when.
/// </summary>
public class StudentProfileIdentityConfigurationTests
{
    [Test]
    public void ShouldMapTheVerificationOfTheStudentsNumberAsOptionalColumns()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new StudentProfileConfiguration());

        var entity = builder.Model.FindEntityType(typeof(StudentProfile))!;

        entity.FindProperty(nameof(StudentProfile.IdentityVerifiedAt))!.IsNullable.ShouldBeTrue();
        entity.FindProperty(nameof(StudentProfile.IdentityVerifiedAt))!.ClrType.ShouldBe(typeof(DateTimeOffset?));
        entity.FindProperty(nameof(StudentProfile.IdentityVerifiedBy))!
            .GetMaxLength()
            .ShouldBe(UserDetails.IdentityVerifiedByMaxLength);
    }
}
