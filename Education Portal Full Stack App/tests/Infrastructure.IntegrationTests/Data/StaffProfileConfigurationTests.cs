using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The staff profile table (EDP-52): the length limits of the code, qualification and designation, and the two unique
/// indexes that keep one profile per person and one employee code per school. The rules of each track and the tenant
/// isolation are covered by the functional tests.
/// </summary>
public class StaffProfileConfigurationTests
{
    [Test]
    public void ShouldLimitTheEmployeeCodeQualificationAndDesignationAsTheDomainDoes()
    {
        var entity = MapStaffProfile();

        entity.FindProperty(nameof(StaffProfile.EmployeeCode))!.GetMaxLength().ShouldBe(StaffProfile.EmployeeCodeMaxLength);
        entity.FindProperty(nameof(StaffProfile.HighestQualification))!.GetMaxLength().ShouldBe(StaffProfile.QualificationMaxLength);
        entity.FindProperty(nameof(StaffProfile.Designation))!.GetMaxLength().ShouldBe(StaffProfile.DesignationMaxLength);
    }

    [Test]
    public void ShouldKeepOneProfilePerPersonAndOneEmployeeCodePerSchool()
    {
        var entity = MapStaffProfile();

        entity.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(StaffProfile.SchoolId), nameof(StaffProfile.UserDetailsId) }));
        entity.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(StaffProfile.SchoolId), nameof(StaffProfile.EmployeeCode) }));
    }

    private static IMutableEntityType MapStaffProfile()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new StaffProfileConfiguration());
        return builder.Model.FindEntityType(typeof(StaffProfile))!;
    }
}
