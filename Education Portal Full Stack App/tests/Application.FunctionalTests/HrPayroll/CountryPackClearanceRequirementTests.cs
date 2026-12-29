using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffClearance;
using EducationPortal.Application.HrPayroll.Commands.UpdateStaffClearanceStatus;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// The per-country-pack clearance requirements (EDP-53). No pack has a requirement list yet, so every pack passes without any
/// clearance; the gate that enforces a list is proved with a real database and a real clearance record.
/// </summary>
public class CountryPackClearanceRequirementTests : TestBase
{
    [Test]
    public async Task ShouldRequireNoClearanceForAPackWithoutAList()
    {
        var school = await TestApp.AddSchoolAsync("Pack Empty", "pack-empty.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@pack-empty.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var staff = await AddStaffAsync(school.Id, "Sana", "Teacher");

        CountryPackClearanceRequirements.For("AE").ShouldBeEmpty();
        await RunGateAsync(school.Id, staff, "AE");
    }

    [Test]
    public async Task ShouldRefuseAPersonWithoutARequiredVerifiedClearanceAndPassOneWithIt()
    {
        var school = await TestApp.AddSchoolAsync("Pack Gate", "pack-gate.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@pack-gate.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var staff = await AddStaffAsync(school.Id, "Omar", "Driver");

        // With a required list in place, the missing clearance is refused.
        await Should.ThrowAsync<ClearanceRequiredException>(() =>
            RunRequiredAsync(school.Id, staff, [ClearanceType.DrivingLicence]));

        TestApp.UseTenant(school.Id);
        var clearance = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = staff, CampusId = campus, Type = ClearanceType.DrivingLicence });
        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = clearance, Status = ClearanceStatus.Verified, ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1) });

        await RunRequiredAsync(school.Id, staff, [ClearanceType.DrivingLicence]);
    }

    [Test]
    public async Task ShouldPassTheGateForASchoolWhosePackRequiresNoClearance()
    {
        var school = await TestApp.AddSchoolAsync("Pack Bound", "pack-bound.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@pack-bound.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var staff = await AddStaffAsync(school.Id, "Hina", "Warden");

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id));
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        (await context.Schools.SingleAsync(s => s.Id == school.Id)).BindCountryPack("AE", 1);
        await context.SaveChangesAsync(CancellationToken.None);
        var internalId = await context.UserDetails.Where(u => u.PublicId == staff).Select(u => u.Id).SingleAsync();

        await StaffClearanceRules.EnsureRequiredForSchoolAsync(context, TimeProvider.System, school.Id, internalId, CancellationToken.None);
    }

    private static async Task RunGateAsync(int schoolId, Guid staff, string packCode)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var internalId = await context.UserDetails.Where(u => u.PublicId == staff).Select(u => u.Id).SingleAsync();
        await StaffClearanceRules.EnsureRequiredForPackAsync(context, TimeProvider.System, internalId, packCode, CancellationToken.None);
    }

    private static async Task RunRequiredAsync(int schoolId, Guid staff, IReadOnlyList<ClearanceType> required)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var internalId = await context.UserDetails.Where(u => u.PublicId == staff).Select(u => u.Id).SingleAsync();
        foreach (var type in required)
        {
            await StaffClearanceRules.EnsureClearedAsync(context, TimeProvider.System, internalId, type, CancellationToken.None);
        }
    }

    private static async Task<Guid> AddStaffAsync(int schoolId, string firstName, string lastName)
    {
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = UserType.Teacher });
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
