using EducationPortal.Application.StaffProfiles.Commands.DecideIbanChange;
using EducationPortal.Application.StaffProfiles.Commands.UnmaskStaffSecureField;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Application.StaffProfiles.Queries.GetIbanChanges;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.StaffProfiles.Commands.SetStaffSecureDetails;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffProfile;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffProfiles;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StaffProfiles;

/// <summary>
/// A signed-in user whose role gives no rights on the HR &amp; Payroll module (here: rights on Students only) is refused
/// every staff use case, even though the module is on and the user is assigned to the campus (EDP-52, SEC-AUTHZ-02).
/// </summary>
public class StaffNoRightDenialTests : TestBase
{
    private static readonly DateOnly Dob = new(1990, 5, 1);
    private static readonly DateOnly Joining = new(2026, 8, 1);

    [Test]
    public async Task ShouldRefuseEveryStaffUseCaseToAUserWithNoRightOnHrPayroll()
    {
        var school = await SetUpSchoolAsync("No Right Staff", "no-right-staff.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Hina", "Khan", UserType.Teacher);
        var profileId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));
        var newPerson = await AddPersonAsync("Ali", "Raza", UserType.Staff);

        // The reader has a role with rights on Students only, and is assigned to the campus.
        var userId = await TestApp.RunAsUserAsync(school.Id, "reader@no-right-staff.localhost", TestApp.AdministratorPassword, []);
        await GiveStudentsOnlyRightsAsync(school.Id, userId, campusId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<EducationPortal.Application.StaffProfiles.Dtos.StaffProfileListItemDto>>(new GetStaffProfilesQuery()));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<EducationPortal.Application.StaffProfiles.Dtos.StaffProfileDto>(new GetStaffProfileQuery { Id = profileId }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(TeachingCommand(newPerson, campusId)));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, RegionalStaffId = "RSI-7" }));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<IbanChangeDto>>(new GetIbanChangesQuery { StaffId = profileId }));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new DecideIbanChangeCommand { ChangeId = Guid.NewGuid(), Approve = true }));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<string>(new UnmaskStaffSecureFieldCommand { Id = profileId, Field = StaffSecureField.Iban }));
    }

    private static OnboardStaffCommand TeachingCommand(Guid person, Guid campusId) => new()
    {
        UserDetailsId = person,
        CampusId = campusId,
        Track = StaffTrack.Teaching,
        ContractType = StaffContractType.Permanent,
        DateOfBirth = Dob,
        JoiningDate = Joining,
        HighestQualification = "MSc Mathematics",
        MaxWeeklyPeriods = 24,
        SubstituteEligible = true,
    };

    private static async Task<Guid> AddPersonAsync(string firstName, string lastName, UserType type) =>
        await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = type });

    private static async Task<(Guid PublicId, string Code)> MainCampusAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        return (campus.PublicId, campus.Code);
    }

    /// <summary>A role with View and Create on Students only, and the user assigned to the main campus.</summary>
    private static async Task GiveStudentsOnlyRightsAsync(int schoolId, string userId, Guid campusPublicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, "Registrar");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Students);
        var campus = await context.Campuses.SingleAsync(c => c.PublicId == campusPublicId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, true, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        await context.SaveChangesAsync();
    }

    /// <summary>A school with the HR &amp; Payroll, Staff and Students modules and an administrator.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll, ModuleCode.Staff, ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }
}
