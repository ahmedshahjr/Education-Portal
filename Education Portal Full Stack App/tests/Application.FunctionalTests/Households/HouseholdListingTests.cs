using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.Households.Dtos;
using EducationPortal.Application.Households.Queries.GetHouseholdProfile;
using EducationPortal.Application.Households.Queries.GetHouseholds;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Households.Commands.UnlinkStudentFromHousehold;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.Parents.Commands.UnlinkStudent;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Entities;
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
    public async Task ShouldRefuseUnlinkingTheLastGuardianWithLegalCustody()
    {
        var school = await SetUpSchoolAsync("Unlink Custody", "unlink-custody.localhost");
        TestApp.UseTenant(school.Id);
        var parent = await AddParentAsync("Hina", "Khan", "+15555550131");
        var ali = await AdmitAsync("Ali", "Khan");
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = parent, StudentId = ali });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand { ParentId = parent, StudentId = ali, HasLegalCustody = true, ReceivesFinancialNotices = true });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UnlinkStudentCommand { ParentId = parent, StudentId = ali }));
    }

    [Test]
    public async Task ShouldUnlinkAGuardianWhenAnotherStillHoldsCustodyAndNotices()
    {
        var school = await SetUpSchoolAsync("Unlink Spare", "unlink-spare.localhost");
        TestApp.UseTenant(school.Id);
        var first = await AddParentAsync("Hina", "Khan", "+15555550141");
        var second = await AddParentAsync("Tariq", "Khan", "+15555550142");
        var ali = await AdmitAsync("Ali", "Khan");
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = first, StudentId = ali });
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = second, StudentId = ali });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand { ParentId = first, StudentId = ali, HasLegalCustody = true, ReceivesFinancialNotices = true });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand { ParentId = second, StudentId = ali, HasLegalCustody = true, ReceivesFinancialNotices = true });

        await TestApp.SendAsync(new UnlinkStudentCommand { ParentId = first, StudentId = ali });
    }

    [Test]
    public async Task ShouldAuditAStudentPlacedInAndTakenOutOfAHousehold()
    {
        var school = await SetUpSchoolAsync("Household Audit", "household-audit.localhost");
        TestApp.UseTenant(school.Id);
        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-AUDIT" });
        var ali = await AdmitAsync("Ali", "Khan");

        await PlaceAsync(family, ali);
        await TestApp.SendAsync(new UnlinkStudentFromHouseholdCommand { HouseholdId = family, StudentId = ali, Reason = "Moved to a new family" });

        var events = await HouseholdAuditEventsAsync(school.Id);
        events.Count(e => e.EventType == SecurityAuditEventType.HouseholdStudentLinked).ShouldBe(1);
        events.Count(e => e.EventType == SecurityAuditEventType.HouseholdStudentUnlinked).ShouldBe(1);
        (events.Single(e => e.EventType == SecurityAuditEventType.HouseholdStudentUnlinked).Details ?? string.Empty).ShouldNotContain("Moved to a new family");
    }

    private static async Task<List<SecurityAuditEvent>> HouseholdAuditEventsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents.AsNoTracking()
            .Where(e => e.ActorSchoolId == schoolId && (e.EventType == SecurityAuditEventType.HouseholdStudentLinked || e.EventType == SecurityAuditEventType.HouseholdStudentUnlinked))
            .ToListAsync();
    }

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
    public async Task ShouldShowAGuardianAsPrimaryBeforeAnyCustodyIsSet()
    {
        var school = await SetUpSchoolAsync("Listing Imported", "listing-imported.localhost");
        TestApp.UseTenant(school.Id);
        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-I" });
        var parent = await AddParentAsync("Hina", "Khan", "+15555550113");
        var ali = await AdmitAsync("Ali", "Khan");
        await PlaceAsync(family, ali);
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = parent, StudentId = ali });

        var list = await TestApp.SendAsync<IReadOnlyList<HouseholdListItemDto>>(new GetHouseholdsQuery());

        var row = list.ShouldHaveSingleItem();
        row.PrimaryGuardianName.ShouldBe("Hina Khan");
        row.PrimaryGuardianPhone.ShouldBe("+15555550113");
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
    [Test]
    public async Task ShouldShowTheCampusesOfTheStudentsAndFilterByCampus()
    {
        var school = await SetUpSchoolAsync("Listing Campus", "listing-campus.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var onCampus = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-CAMP" });
        var offCampus = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-NOCAMP" });
        var ali = await AdmitAsync("Ali", "Yousuf");
        var sara = await AdmitAsync("Sara", "Yousuf");
        await PlaceAsync(onCampus, ali);
        await PlaceAsync(offCampus, sara);
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = ali, CampusIds = [campus] });

        var list = await TestApp.SendAsync<IReadOnlyList<HouseholdListItemDto>>(new GetHouseholdsQuery());
        list.Single(h => h.Code == "HH-CAMP").Campuses.ShouldBe([Campus.MainName]);
        list.Single(h => h.Code == "HH-NOCAMP").Campuses.ShouldBeEmpty();

        var filtered = await TestApp.SendAsync<IReadOnlyList<HouseholdListItemDto>>(new GetHouseholdsQuery { CampusId = campus });
        filtered.Select(h => h.Code).ShouldBe(["HH-CAMP"]);
    }

    [Test]
    public async Task ShouldFindAHouseholdByAStudentsName()
    {
        var school = await SetUpSchoolAsync("Listing Student Name", "listing-student-name.localhost");
        TestApp.UseTenant(school.Id);
        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-NAME" });
        await PlaceAsync(family, await AdmitAsync("Hamza", "Riaz"));

        var found = await TestApp.SendAsync<IReadOnlyList<HouseholdListItemDto>>(new GetHouseholdsQuery { Search = "hamza" });
        found.Select(h => h.Code).ShouldBe(["HH-NAME"]);

        var none = await TestApp.SendAsync<IReadOnlyList<HouseholdListItemDto>>(new GetHouseholdsQuery { Search = "nobody-by-this-name" });
        none.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldShowTheStatusAndCampusesOfEachSiblingInTheProfile()
    {
        var school = await SetUpSchoolAsync("Profile Siblings", "profile-siblings.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-SIB" });
        var ali = await AdmitAsync("Ali", "Rashid");
        await PlaceAsync(family, ali);
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = ali, CampusIds = [campus] });

        var profile = await TestApp.SendAsync<HouseholdProfileDto>(new GetHouseholdProfileQuery(family));

        var sibling = profile.Siblings.ShouldHaveSingleItem();
        sibling.Status.ShouldBe(StudentStatus.Active);
        sibling.Campuses.ShouldBe([Campus.MainName]);
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }
}
