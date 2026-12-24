using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Households.Commands.AutoLinkSiblings;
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
/// Sibling auto-linking (EDP-31): a student with no household joins the household of a sibling with the same guardian phone.
/// Only one matching household is used, a sibling of another school never matches (SEC-AUTHZ-03), and the Students module
/// must be on (SEC-AUTHZ-04).
/// </summary>
public class AutoLinkSiblingsTests : TestBase
{
    [Test]
    public async Task ShouldLinkAStudentToASiblingsHouseholdWhenThePhoneMatchesInAnyFormat()
    {
        var school = await SetUpSchoolAsync("Auto Link", "auto-link.localhost");
        TestApp.UseTenant(school.Id);
        var first = await AdmitAsync("Ali", "Khan", "+15555550100");
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-AL1" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = first, Reason = "Siblings" });
        var second = await AdmitAsync("Sara", "Khan", "+1 555-555-0100");
        // The admission form already linked her, so unlink her first to test the command on its own.
        await TestApp.SendAsync(new UnlinkStudentFromHouseholdCommand { HouseholdId = household, StudentId = second, Reason = "Test reset" });

        var result = await TestApp.SendAsync<AutoLinkSiblingsResult>(new AutoLinkSiblingsCommand { StudentId = second });

        result.Linked.ShouldBeTrue();
        result.MatchingHouseholds.ShouldBe(1);
        var linked = await ReadProfileAsync(school.Id, second);
        linked.HouseholdId.ShouldNotBeNull();
        linked.HouseholdLinkReason.ShouldBe(AutoLinkSiblingsCommandHandler.AutoLinkReason);
    }

    [Test]
    public async Task ShouldNotLinkWhenNoSiblingHasAHousehold()
    {
        var school = await SetUpSchoolAsync("Auto None", "auto-none.localhost");
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan", "+15555550101");

        var result = await TestApp.SendAsync<AutoLinkSiblingsResult>(new AutoLinkSiblingsCommand { StudentId = student });

        result.Linked.ShouldBeFalse();
        result.MatchingHouseholds.ShouldBe(0);
        (await ReadProfileAsync(school.Id, student)).HouseholdId.ShouldBeNull();
    }

    [Test]
    public async Task ShouldNotLinkWhenThePhoneDiffers()
    {
        var school = await SetUpSchoolAsync("Auto Phone", "auto-phone.localhost");
        TestApp.UseTenant(school.Id);
        var first = await AdmitAsync("Ali", "Khan", "+15555550102");
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-AL2" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = first, Reason = "Siblings" });
        var other = await AdmitAsync("Omar", "Ali", "+15555550199");

        var result = await TestApp.SendAsync<AutoLinkSiblingsResult>(new AutoLinkSiblingsCommand { StudentId = other });

        result.Linked.ShouldBeFalse();
        (await ReadProfileAsync(school.Id, other)).HouseholdId.ShouldBeNull();
    }

    [Test]
    public async Task ShouldNotLinkWhenSeveralHouseholdsMatch()
    {
        var school = await SetUpSchoolAsync("Auto Many", "auto-many.localhost");
        TestApp.UseTenant(school.Id);
        var first = await AdmitAsync("Ali", "Khan", "+15555550103");
        var firstHousehold = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-AL3" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = firstHousehold, StudentId = first, Reason = "One" });
        var second = await AdmitAsync("Sara", "Khan", "+15555550103");
        var secondHousehold = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-AL4" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = secondHousehold, StudentId = second, Reason = "Two" });
        var third = await AdmitAsync("Zara", "Khan", "+15555550103");

        var result = await TestApp.SendAsync<AutoLinkSiblingsResult>(new AutoLinkSiblingsCommand { StudentId = third });

        result.Linked.ShouldBeFalse();
        result.MatchingHouseholds.ShouldBe(2);
        (await ReadProfileAsync(school.Id, third)).HouseholdId.ShouldBeNull();
    }

    [Test]
    public async Task ShouldNotMatchASiblingOfAnotherSchool()
    {
        var mine = await SetUpSchoolAsync("Auto Mine", "auto-mine.localhost");
        var theirs = await SetUpSchoolAsync("Auto Theirs", "auto-theirs.localhost");
        TestApp.UseTenant(theirs.Id);
        var theirStudent = await AdmitAsync("Ali", "Khan", "+15555550104");
        var theirHousehold = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-AL5" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = theirHousehold, StudentId = theirStudent, Reason = "Theirs" });
        TestApp.UseTenant(mine.Id);
        var mineStudent = await AdmitAsync("Sara", "Khan", "+15555550104");

        var result = await TestApp.SendAsync<AutoLinkSiblingsResult>(new AutoLinkSiblingsCommand { StudentId = mineStudent });

        result.Linked.ShouldBeFalse();
        (await ReadProfileAsync(mine.Id, mineStudent)).HouseholdId.ShouldBeNull();
    }

    [Test]
    public async Task ShouldLinkTheSiblingsHouseholdWhenTheAdmissionFormIsSaved()
    {
        var school = await SetUpSchoolAsync("Auto Form", "auto-form.localhost");
        TestApp.UseTenant(school.Id);
        var first = await AdmitAsync("Ali", "Khan", "+15555550105");
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-AL6" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = first, Reason = "Siblings" });

        var second = await AdmitAsync("Sara", "Khan", "+1 555-555-0105");

        var linked = await ReadProfileAsync(school.Id, second);
        linked.HouseholdId.ShouldNotBeNull();
        linked.HouseholdLinkReason.ShouldBe(AutoLinkSiblingsCommandHandler.AutoLinkReason);
    }

    [Test]
    public async Task ShouldNotLinkTheAdmissionFormWhenSeveralHouseholdsMatch()
    {
        var school = await SetUpSchoolAsync("Auto Form Many", "auto-form-many.localhost");
        TestApp.UseTenant(school.Id);
        var first = await AdmitAsync("Ali", "Khan", "+15555550106");
        var firstHousehold = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-AL7" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = firstHousehold, StudentId = first, Reason = "One" });
        var second = await AdmitAsync("Sara", "Khan", "+15555550106");
        var secondHousehold = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-AL8" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = secondHousehold, StudentId = second, Reason = "Two" });

        var third = await AdmitAsync("Zara", "Khan", "+15555550106");

        (await ReadProfileAsync(school.Id, third)).HouseholdId.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAutoLinkWhenTheStudentsModuleIsOff()
    {
        // The module is switched off before the school makes any call, so no cached entitlement allows it (ADR-012).
        var school = await TestApp.AddSchoolAsync("Auto Module", "auto-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@auto-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await SwitchModuleAsync(ModuleCode.Students, active: false); // a core module the master can switch off
        TestApp.UseTenant(school.Id);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<AutoLinkSiblingsResult>(new AutoLinkSiblingsCommand { StudentId = Guid.NewGuid() }));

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

    private static async Task<Guid> AdmitAsync(string firstName, string lastName, string guardianPhone) =>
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
            GuardianPhone = guardianPhone,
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
