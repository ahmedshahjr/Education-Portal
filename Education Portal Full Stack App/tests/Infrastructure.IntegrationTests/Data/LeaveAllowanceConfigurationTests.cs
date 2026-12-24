using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The leave allowance table (EDP-63): one allowance per staff member, leave type and year, so a second one cannot be
/// stored for the same person. The tenant isolation and the use cases are covered by the functional tests.
/// </summary>
public class LeaveAllowanceConfigurationTests
{
    [Test]
    public void ShouldKeepOneAllowancePerSchoolStaffMemberLeaveTypeAndYear()
    {
        var entity = MapEntity<LeaveAllowance>(new LeaveAllowanceConfiguration());

        entity.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[]
        {
            nameof(LeaveAllowance.SchoolId),
            nameof(LeaveAllowance.UserDetailsId),
            nameof(LeaveAllowance.Type),
            nameof(LeaveAllowance.Year),
        }));
    }

    [Test]
    public void ShouldStoreTheLeaveTypeAsItsNumber()
    {
        var entity = MapEntity<LeaveAllowance>(new LeaveAllowanceConfiguration());

        entity.FindProperty(nameof(LeaveAllowance.Type))!.GetValueConverter().ShouldBeNull();
    }

    private static IMutableEntityType MapEntity<T>(IEntityTypeConfiguration<T> configuration) where T : class
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(configuration);
        return builder.Model.FindEntityType(typeof(T))!;
    }
}
