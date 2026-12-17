using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.Households.Dtos;
using EducationPortal.Application.Households.Queries.GetHouseholdProfile;
using EducationPortal.Application.Households.Queries.GetHouseholds;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Households;

/// <summary>
/// The households list and a household's profile (EDP-31). The list shows the primary guardian and the student count, filters
/// to multi-sibling households and matches search text. The profile shows each guardian's four flags for each student. Another
/// school's household is not found (SEC-AUTHZ-03) and the Students module must be on (SEC-AUTHZ-04).
/// </summary>
public class HouseholdListingTests : TestBase
{
    [Test]
    public async Task ShouldListHouseholdsWithThePrimaryGuardianAndStudentCount()
    {
        var school = await SetUpSchoolAsync("Listing One", "listing-one.localhost");
        TestApp.UseTenant(school.Id);
        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-A" });
        var parent = await AddParentAsync("Hina", "Khan", "+15555550111");
        var ali = await AdmitAsync("Ali", "Khan");
        var sara = await AdmitAsync("Sara", "Khan");
        await PlaceAsync(family, ali);
        await PlaceAsync(family, sara);
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = parent, StudentId = ali });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand { ParentId = parent, StudentId = ali, HasLegalCustody = true, ReceivesFinancialNotices = true });

        var list = await TestApp.SendAsync<IReadOnlyList<HouseholdListItemDto>>(new GetHouseholdsQuery());

        var row = list.ShouldHaveSingleItem();
        row.Code.ShouldBe("HH-A");
        row.PrimaryGuardianName.ShouldBe("Hina Khan");
        row.PrimaryGuardianPhone.ShouldBe("+15555550111");
        row.LinkedStudentsCount.ShouldBe(2);
    }

    [Test]
    public async Task ShouldFilterToMultiSiblingHouseholdsAndSearchByGuardian()
    {
        var school = await SetUpSchoolAsync("Listing Filter", "listing-filter.localhost");
        TestApp.UseTenant(school.Id);
        var twins = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-TWIN" });
        var single = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-ONE" });
        await PlaceAsync(twins, await AdmitAsync("Ali", "Ahmed"));
        await PlaceAsync(twins, await AdmitAsync("Sara", "Ahmed"));
        await PlaceAsync(single, await AdmitAsync("Zain", "Malik"));

        var multi = await TestApp.SendAsync<IReadOnlyList<HouseholdListItemDto>>(new GetHouseholdsQuery { MultiSiblingsOnly = true });
        multi.Select(h => h.Code).ShouldBe(["HH-TWIN"]);

        var byCode = await TestApp.SendAsync<IReadOnlyList<HouseholdListItemDto>>(new GetHouseholdsQuery { Search = "one" });
        byCode.Select(h => h.Code).ShouldBe(["HH-ONE"]);
    }

    [Test]
    public async Task ShouldShowEachGuardianWithTheirFourFlagsAndTheStudents()
    {
        var school = await SetUpSchoolAsync("Listing Profile", "listing-profile.localhost");
        TestApp.UseTenant(school.Id);
        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-P" });
        var parent = await AddParentAsync("Hina", "Khan", "+15555550112");
        var ali = await AdmitAsync("Ali", "Khan");
        await PlaceAsync(family, ali);
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = parent, StudentId = ali });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = parent, StudentId = ali, HasLegalCustody = true, CanCollectStudent = true, ReceivesAcademicNotices = false, ReceivesFinancialNotices = true,
        });

        var profile = await TestApp.SendAsync<HouseholdProfileDto>(new GetHouseholdProfileQuery(family));

        profile.Code.ShouldBe("HH-P");
        var guardian = profile.Guardians.ShouldHaveSingleItem();
        guardian.GuardianName.ShouldBe("Hina Khan");
        guardian.StudentName.ShouldBe("Ali Khan");
        guardian.HasLegalCustody.ShouldBeTrue();
        guardian.CanCollectStudent.ShouldBeTrue();
        guardian.ReceivesAcademicNotices.ShouldBeFalse();
        guardian.ReceivesFinancialNotices.ShouldBeTrue();
        profile.Siblings.Select(s => s.StudentId).ShouldBe([ali]);
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsHouseholdProfile()
    {
        var mine = await SetUpSchoolAsync("Listing Mine", "listing-mine.localhost");
        var theirs = await SetUpSchoolAsync("Listing Theirs", "listing-theirs.localhost");
        TestApp.UseTenant(theirs.Id);
        var otherFamily = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-X" });
        TestApp.UseTenant(mine.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<HouseholdProfileDto>(new GetHouseholdProfileQuery(otherFamily)));
    }

    [Test]
    public async Task ShouldRefuseTheListWhenTheStudentsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Listing Module", "listing-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@listing-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await SwitchModuleAsync(ModuleCode.Students, active: false);
        TestApp.UseTenant(school.Id);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<HouseholdListItemDto>>(new GetHouseholdsQuery()));

        refused.ModuleCode.ShouldBe(ModuleCode.Students);
    }

    private static async Task PlaceAsync(Guid household, Guid student) =>
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = student, Reason = "Registration" });

    private static async Task<Guid> AddParentAsync(string firstName, string lastName, string phone) =>
        await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = UserType.Parent, Phone = phone });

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

    private static async Task SwitchModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }

    /// <summary>A school with the Students and Staff modules and an administrator.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }
}
