using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The encrypted identity number of a person (EDP-27) has room for the field encryption envelope (EDP-4). The verification
/// of the number (who verified it and when) is a nullable UTC time and an Identity user id. The enum storage of the document
/// is covered by the functional identifier tests.
/// </summary>
public class UserDetailsConfigurationTests
{
    [Test]
    public void ShouldMapTheEncryptedNumberWithItsLength()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new UserDetailsConfiguration());

        var entity = builder.Model.FindEntityType(typeof(UserDetails))!;

        entity.FindProperty(nameof(UserDetails.IdentityNumberEncrypted))!
            .GetMaxLength()
            .ShouldBe(UserDetails.IdentityNumberEncryptedMaxLength);
    }

    [Test]
    public void ShouldMapTheVerificationOfTheNumberAsOptionalColumns()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new UserDetailsConfiguration());

        var entity = builder.Model.FindEntityType(typeof(UserDetails))!;

        entity.FindProperty(nameof(UserDetails.IdentityVerifiedAt))!.IsNullable.ShouldBeTrue();
        entity.FindProperty(nameof(UserDetails.IdentityVerifiedAt))!.ClrType.ShouldBe(typeof(DateTimeOffset?));
        entity.FindProperty(nameof(UserDetails.IdentityVerifiedBy))!
            .GetMaxLength()
            .ShouldBe(UserDetails.IdentityVerifiedByMaxLength);
    }
}
