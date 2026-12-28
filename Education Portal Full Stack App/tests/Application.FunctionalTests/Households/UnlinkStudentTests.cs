using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.Households.Commands.UnlinkStudentFromHousehold;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Households;

/// <summary>
/// Taking a student out of a household, with a reason (EDP-31). The household must be of the school (another school's is a
/// 404), a student in another household is left alone, and the Students module must be on (SEC-AUTHZ-03, SEC-AUTHZ-04).
/// </summary>
public class UnlinkStudentTests : TestBase
{
    [Test]
    public async Task ShouldTakeAStudentOutOfTheHouseholdWithAReason()
    {
        var school = await SetUpSchoolAsync("Unlink One", "unlink-one.localhost");
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-U1" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = student, Reason = "Siblings" });

        await TestApp.SendAsync(new UnlinkStudentFromHouseholdCommand { HouseholdId = household, StudentId = student, Reason = "  Moved house  " });

        var profile = await ReadProfileAsync(school.Id, student);
        profile.HouseholdId.ShouldBeNull();
        profile.HouseholdLinkReason.ShouldBe("Moved house");
    }

    [Test]
    public async Task ShouldLeaveAStudentAloneWhenTheyAreInAnotherHousehold()
    {
        var school = await SetUpSchoolAsync("Unlink Other", "unlink-other.localhost");
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        var current = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-U2" });
        var wrong = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-U3" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = current, StudentId = student, Reason = "Siblings" });

        await TestApp.SendAsync(new UnlinkStudentFromHouseholdCommand { HouseholdId = wrong, StudentId = student, Reason = "Not theirs" });

        var profile = await ReadProfileAsync(school.Id, student);
        profile.HouseholdId.ShouldNotBeNull();
        profile.HouseholdLinkReason.ShouldBe("Siblings");
    }

    [Test]
    public async Task ShouldRefuseAReasonThatIsEmpty()
    {
        var school = await SetUpSchoolAsync("Unlink Reason", "unlink-reason.localhost");
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-U4" });

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new UnlinkStudentFromHouseholdCommand { HouseholdId = household, StudentId = student, Reason = " " }));
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsHousehold()
    {
        var mine = await SetUpSchoolAsync("Unlink Mine", "unlink-mine.localhost");
        var theirs = await SetUpSchoolAsync("Unlink Theirs", "unlink-theirs.localhost");
        TestApp.UseTenant(theirs.Id);
        var otherHousehold = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-U5" });
        TestApp.UseTenant(mine.Id);
        var student = await AdmitAsync("Ali", "Khan");

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync(new UnlinkStudentFromHouseholdCommand { HouseholdId = otherHousehold, StudentId = student, Reason = "Wrong school" }));
    }

    [Test]
    public async Task ShouldRefuseUnlinkWhenTheStudentsModuleIsOff()
    {
        // The module is switched off before the school makes any call, so no cached entitlement allows it (ADR-012).
        var school = await TestApp.AddSchoolAsync("Unlink Module", "unlink-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@unlink-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await SwitchModuleAsync(ModuleCode.Students, active: false); // a core module the master can switch off
        TestApp.UseTenant(school.Id);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync(new UnlinkStudentFromHouseholdCommand { HouseholdId = Guid.NewGuid(), StudentId = Guid.NewGuid(), Reason = "Off" }));

        refused.ModuleCode.ShouldBe(ModuleCode.Students);
    }

    private static async Task SwitchModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> AdmitAsync(string firstName, string lastName) =>
        await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = lastName,
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = Gender.Female,
            FatherName = "Test Father",
            Nationality = "Pakistani",
            Address = "1 Test Road",
            City = "Lahore",
            ClassApplied = "Class 1",
            GuardianPhone = "+15555550100",
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });

    private static async Task<StudentProfile> ReadProfileAsync(int schoolId, Guid studentPublicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var person = await context.UserDetails.AsNoTracking().SingleAsync(u => u.PublicId == studentPublicId);
        return await context.StudentProfiles.AsNoTracking().SingleAsync(s => s.UserDetailsId == person.Id);
    }

    /// <summary>A school with the Students module and an administrator. The modules are switched on for this school only.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }
}
