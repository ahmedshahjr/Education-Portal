using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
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
/// Creating a household and placing a student in it, with a reason (EDP-31). A household is unique by code within its school,
/// another school's household is not found (SEC-AUTHZ-03), the student needs an admission form, and the Students module must
/// be on (SEC-AUTHZ-04). Households belong to the school, not to a campus, so there is no campus denial here.
/// </summary>
public class HouseholdLinkTests : TestBase
{
    [Test]
    public async Task ShouldCreateAHouseholdAndPlaceAStudentInItWithAReason()
    {
        var school = await SetUpSchoolAsync("Households One", "households-one.localhost");
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "hh-0042" });

        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = student, Reason = "  Siblings, same parents  " });

        var linked = await ReadProfileAsync(school.Id, student);
        linked.HouseholdId.ShouldNotBeNull();
        linked.HouseholdLinkReason.ShouldBe("Siblings, same parents");
        (await ReadHouseholdCodeAsync(school.Id, household)).ShouldBe("HH-0042");
    }

    [Test]
    public async Task ShouldRefuseAHouseholdCodeThatIsAlreadyTakenInTheSchool()
    {
        var school = await SetUpSchoolAsync("Households Code", "households-code.localhost");
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-1" });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "hh-1" }));
    }

    [Test]
    public async Task ShouldRefuseOnlyOneOfTwoSimultaneousCreatesWithTheSameCode()
    {
        var school = await SetUpSchoolAsync("Households Race", "households-race.localhost");
        TestApp.UseTenant(school.Id);

        var attempts = Enumerable.Range(0, 8)
            .Select(_ => TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-RACE" }))
            .ToList();
        var results = await Task.WhenAll(attempts.Select(a => AwaitOutcomeAsync(a)));

        results.Count(r => r == Outcome.Created).ShouldBe(1);
        results.Count(r => r == Outcome.CodeTaken).ShouldBe(results.Length - 1);
        results.ShouldNotContain(Outcome.DatabaseError);
    }

    private enum Outcome { Created, CodeTaken, DatabaseError }

    private static async Task<Outcome> AwaitOutcomeAsync(Task<Guid> attempt)
    {
        try
        {
            await attempt;
            return Outcome.Created;
        }
        catch (ValidationException)
        {
            return Outcome.CodeTaken;
        }
        catch (DbUpdateException)
        {
            return Outcome.DatabaseError;
        }
    }

    [Test]
    public async Task ShouldRefuseALinkWithoutAReason()
    {
        var school = await SetUpSchoolAsync("Households Reason", "households-reason.localhost");
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-2" });

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = student, Reason = " " }));
    }

    [Test]
    public async Task ShouldRefuseAStudentWithNoAdmissionForm()
    {
        var school = await SetUpSchoolAsync("Households Form", "households-form.localhost");
        TestApp.UseTenant(school.Id);
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-3" });
        var person = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Ali", LastName = "Khan", UserType = UserType.Student });

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = person, Reason = "Trial" }));
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsHousehold()
    {
        var mine = await SetUpSchoolAsync("Households Mine", "households-mine.localhost");
        var theirs = await SetUpSchoolAsync("Households Theirs", "households-theirs.localhost");
        TestApp.UseTenant(theirs.Id);
        var otherHousehold = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-9" });
        TestApp.UseTenant(mine.Id);
        var student = await AdmitAsync("Ali", "Khan");

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = otherHousehold, StudentId = student, Reason = "Wrong school" }));
    }

    [Test]
    public async Task ShouldRefuseHouseholdWorkWhenTheStudentsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Households Module", "households-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@households-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await SwitchModuleAsync(ModuleCode.Students, active: false); // a core module the master can switch off
        TestApp.UseTenant(school.Id);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-4" }));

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

    private static async Task<string> ReadHouseholdCodeAsync(int schoolId, Guid householdPublicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return (await context.Households.AsNoTracking().SingleAsync(h => h.PublicId == householdPublicId)).Code;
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
