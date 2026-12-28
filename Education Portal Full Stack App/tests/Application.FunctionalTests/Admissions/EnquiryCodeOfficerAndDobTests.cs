using EducationPortal.Application.Admissions.Commands.AddEnquiryFollowUp;
using EducationPortal.Application.Admissions.Commands.AssignEnquiryOfficer;
using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiries;
using EducationPortal.Application.Admissions.Queries.GetEnquiryOfficers;
using EducationPortal.Application.Admissions.Queries.GetEnrolmentPreview;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Admissions;

/// <summary>
/// The enquiry code, the officer and the date of birth (EDP-28). Each rule is tested for the valid case, the rejected case,
/// the boundary, and the denial cases: another school, a campus the user may not act on, and the Admissions module off.
/// </summary>
public class EnquiryCodeOfficerAndDobTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Test]
    public async Task ShouldNumberEnquiriesPerSchoolWithTheYearOfSubmission()
    {
        var one = await SetUpSchoolAsync("Code One", "code-one.localhost");
        var campusOne = await MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var first = await TestApp.SendAsync<Guid>(Enquiry(campusOne, "Child One", "+15555551001"));
        var second = await TestApp.SendAsync<Guid>(Enquiry(campusOne, "Child Two", "+15555551002"));

        var year = DateTime.UtcNow.Year;
        (await ListedAsync(first)).Code.ShouldBe($"ENQ-{year}-0001");
        (await ListedAsync(second)).Code.ShouldBe($"ENQ-{year}-0002");

        // Another school starts its own sequence, so the same number is unique per school, not globally.
        var two = await SetUpSchoolAsync("Code Two", "code-two.localhost");
        var campusTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var ofTwo = await TestApp.SendAsync<Guid>(Enquiry(campusTwo, "Child One", "+15555551001"));

        (await ListedAsync(ofTwo)).Code.ShouldBe($"ENQ-{year}-0001");
    }

    [Test]
    public async Task ShouldRefuseASecondOpenEnquiryForTheSameChildAndParentPhone()
    {
        var school = await SetUpSchoolAsync("Duplicate Open", "duplicate-open.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var first = await TestApp.SendAsync<Guid>(Enquiry(campus, "Amina Khan", "+15555552001"));

        // Same child (names compared without case) and same phone: refused while the first one is open.
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(Enquiry(campus, "AMINA khan", "+15555552001")));

        // Same phone, another child: allowed. Same child, another phone: allowed.
        await TestApp.SendAsync<Guid>(Enquiry(campus, "Omar Khan", "+15555552001"));
        await TestApp.SendAsync<Guid>(Enquiry(campus, "Amina Khan", "+15555552002"));

        (await ListedAsync(first)).Status.ShouldBe(EnquiryStatus.New);
    }

    [Test]
    public async Task ShouldAllowANewEnquiryOnceTheEarlierOneIsClosed()
    {
        var school = await SetUpSchoolAsync("Duplicate Closed", "duplicate-closed.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var first = await TestApp.SendAsync<Guid>(Enquiry(campus, "Hamza Ali", "+15555553001"));
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = first, Status = EnquiryStatus.Closed, ClosingReason = "Parent withdrew the application" });

        var again = await TestApp.SendAsync<Guid>(Enquiry(campus, "Hamza Ali", "+15555553001"));

        (await ListedAsync(again)).Code.ShouldNotBe((await ListedAsync(first)).Code);
    }

    [Test]
    public async Task ShouldRefuseAnEnquiryWithoutADateOfBirth()
    {
        var school = await SetUpSchoolAsync("Dob Missing", "dob-missing.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(Enquiry(campus, "Zara Ahmed", "+15555554001") with { DateOfBirth = default }));
    }

    [Test]
    public async Task ShouldAcceptAChildAgedThreeToThirtyOnTheDayAndRefuseOutsideIt()
    {
        var school = await SetUpSchoolAsync("Dob Range", "dob-range.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var phone = 5555555100;

        // Inside: exactly 3 today, exactly 30 today, and 30 years and 364 days.
        foreach (var dob in new[] { Today.AddYears(-3), Today.AddYears(-30), Today.AddYears(-31).AddDays(1) })
        {
            await TestApp.SendAsync<Guid>(Enquiry(campus, $"Child {++phone}", $"+1{phone}") with { DateOfBirth = dob });
        }

        // Outside: 2 years old, 31 today (turns 31 today), and a date of birth in the future.
        foreach (var dob in new[] { Today.AddYears(-2), Today.AddYears(-31), Today.AddDays(1) })
        {
            await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(Enquiry(campus, $"Child {++phone}", $"+1{phone}") with { DateOfBirth = dob }));
        }
    }

    [Test]
    public async Task ShouldRecordTheScheduledFollowUpAndShowTheEarliestUpcomingOne()
    {
        var school = await SetUpSchoolAsync("Next Follow Up", "next-follow-up.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(Enquiry(campus, "Noor Hassan", "+15555555001"));

        var later = Today.AddDays(5).ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc);
        var sooner = new DateTimeOffset(Today.AddDays(2).ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc));
        var past = new DateTimeOffset(Today.AddDays(-2).ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc));
        await TestApp.SendAsync(new AddEnquiryFollowUpCommand { EnquiryId = id, Kind = FollowUpKind.Call, Note = "Later", ScheduledFor = new DateTimeOffset(later) });
        await TestApp.SendAsync(new AddEnquiryFollowUpCommand { EnquiryId = id, Kind = FollowUpKind.Call, Note = "Sooner", ScheduledFor = sooner });
        await TestApp.SendAsync(new AddEnquiryFollowUpCommand { EnquiryId = id, Kind = FollowUpKind.Note, Note = "Past", ScheduledFor = past });

        (await ListedAsync(id)).NextFollowUpAt.ShouldBe(sooner);
    }

    [Test]
    public async Task ShouldAssignAStaffMemberOnTheSameCampusAsTheOfficer()
    {
        var school = await SetUpSchoolAsync("Officer Ok", "officer-ok.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(Enquiry(campus, "Ibrahim Saleem", "+15555556001"));
        var teacher = await AddStaffAsync(school.Id, UserType.Teacher, await MainCampusIdAsync(school.Id));

        await TestApp.SendAsync(new AssignEnquiryOfficerCommand { EnquiryId = id, OfficerId = teacher.PublicId });

        (await ListedAsync(id)).AssignedOfficerId.ShouldBe(teacher.PublicId);
    }

    [Test]
    public async Task ShouldPreviewTheSiblingsHouseholdBeforeApproval()
    {
        var school = await SetUpSchoolAsync("Preview Household", "preview-household.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var sibling = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = "Sara",
            LastName = "Khan",
            DateOfBirth = new DateOnly(2014, 2, 2),
            Gender = Gender.Female,
            FatherName = "Test Father",
            Nationality = "Pakistani",
            Address = "1 Test Road",
            City = "Lahore",
            ClassApplied = "Class 1",
            GuardianPhone = "+923001234567",
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });
        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-PREVIEW" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = family, StudentId = sibling, Reason = "Registration" });
        var enquiry = await TestApp.SendAsync<Guid>(Enquiry(campus, "New Child", "+923001234567"));

        var preview = await TestApp.SendAsync<EnrolmentPreviewDto>(new GetEnrolmentPreviewQuery { EnquiryId = enquiry });

        preview.MatchedHouseholdCount.ShouldBe(1);
        preview.HouseholdCode.ShouldBe("HH-PREVIEW");
        preview.ChildrenInHousehold.ShouldBe(1);
    }

    [Test]
    public async Task ShouldPreviewNoHouseholdWhenNoSiblingMatchesThePhone()
    {
        var school = await SetUpSchoolAsync("Preview Alone", "preview-alone.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(Enquiry(campus, "Only Child", "+15555556021"));

        var preview = await TestApp.SendAsync<EnrolmentPreviewDto>(new GetEnrolmentPreviewQuery { EnquiryId = enquiry });

        preview.MatchedHouseholdCount.ShouldBe(0);
        preview.HouseholdCode.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseTheEnrolmentPreviewOfAnotherSchoolsEnquiry()
    {
        var two = await SetUpSchoolAsync("Preview Two", "preview-two.localhost");
        var campusTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var enquiryOfTwo = await TestApp.SendAsync<Guid>(Enquiry(campusTwo, "Other Child", "+15555556022"));
        var one = await SetUpSchoolAsync("Preview One", "preview-one.localhost");
        TestApp.UseTenant(one.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<EnrolmentPreviewDto>(new GetEnrolmentPreviewQuery { EnquiryId = enquiryOfTwo }));
    }

    [Test]
    public async Task ShouldFilterEnquiriesByOfficerAndShowTheOfficersName()
    {
        var school = await SetUpSchoolAsync("Officer Filter", "officer-filter.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var first = await TestApp.SendAsync<Guid>(Enquiry(campus, "Hamza Iqbal", "+15555556011"));
        var second = await TestApp.SendAsync<Guid>(Enquiry(campus, "Maryam Iqbal", "+15555556012"));
        var officer = await AddStaffAsync(school.Id, UserType.Teacher, await MainCampusIdAsync(school.Id));
        await TestApp.SendAsync(new AssignEnquiryOfficerCommand { EnquiryId = first, OfficerId = officer.PublicId });

        var mine = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { OfficerId = officer.PublicId });

        mine.Select(e => e.Id).ShouldBe([first]);
        mine.Single().AssignedOfficerName.ShouldNotBeNullOrWhiteSpace();
        (await ListedAsync(second)).AssignedOfficerName.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAnOfficerWhoIsNotStaff()
    {
        var school = await SetUpSchoolAsync("Officer Student", "officer-student.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(Enquiry(campus, "Bilal Raza", "+15555557001"));
        var student = await AddStaffAsync(school.Id, UserType.Student, await MainCampusIdAsync(school.Id));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new AssignEnquiryOfficerCommand { EnquiryId = id, OfficerId = student.PublicId }));
    }

    [Test]
    public async Task ShouldRefuseAnOfficerAssignedToAnotherCampus()
    {
        var school = await SetUpSchoolAsync("Officer Campus", "officer-campus.localhost");
        var main = await MainCampusPublicIdAsync(school.Id);
        await TestApp.AddAsync(Campus.Create(school.Id, "North", "0002"));
        var north = await CampusPublicIdAsync(school.Id, "North");
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(Enquiry(main, "Sana Iqbal", "+15555558001"));
        var teacherOfNorth = await AddStaffAsync(school.Id, UserType.Teacher, await CampusIdAsync(school.Id, "North"));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new AssignEnquiryOfficerCommand { EnquiryId = id, OfficerId = teacherOfNorth.PublicId }));
        (await ListedAsync(id)).AssignedOfficerId.ShouldBeNull();

        // The same person may take an enquiry on their own campus.
        var northId = await TestApp.SendAsync<Guid>(Enquiry(north, "Sana Iqbal", "+15555558002"));
        await TestApp.SendAsync(new AssignEnquiryOfficerCommand { EnquiryId = northId, OfficerId = teacherOfNorth.PublicId });
        (await ListedAsync(northId)).AssignedOfficerId.ShouldBe(teacherOfNorth.PublicId);
    }

    [Test]
    public async Task ShouldRefuseAssigningAnEnquiryOfAnotherSchool()
    {
        var two = await SetUpSchoolAsync("Officer Two", "officer-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var enquiryOfTwo = await TestApp.SendAsync<Guid>(Enquiry(campusOfTwo, "Yusuf Malik", "+15555559001"));

        var one = await SetUpSchoolAsync("Officer One", "officer-one.localhost");
        var teacherOfOne = await AddStaffAsync(one.Id, UserType.Teacher, await MainCampusIdAsync(one.Id));
        TestApp.UseTenant(one.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new AssignEnquiryOfficerCommand { EnquiryId = enquiryOfTwo, OfficerId = teacherOfOne.PublicId }));
    }

    [Test]
    public async Task ShouldRefuseAssigningAnEnquiryToAUserWithNoRightOnItsCampus()
    {
        var school = await SetUpSchoolAsync("Officer Denied", "officer-denied.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(Enquiry(campus, "Layla Nasir", "+15555560001"));
        var teacher = await AddStaffAsync(school.Id, UserType.Teacher, await MainCampusIdAsync(school.Id));
        await TestApp.RunAsUserAsync(school.Id, "clerk@officer-denied.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new AssignEnquiryOfficerCommand { EnquiryId = id, OfficerId = teacher.PublicId }));
    }

    [Test]
    public async Task ShouldRefuseAssigningAnOfficerWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Officer Module Off", "officer-module-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@officer-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new AssignEnquiryOfficerCommand { EnquiryId = Guid.NewGuid(), OfficerId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldOfferOnlyStaffAssignedToTheAskedCampusAsOfficers()
    {
        var school = await SetUpSchoolAsync("Officer List", "officer-list.localhost");
        await TestApp.AddAsync(Campus.Create(school.Id, "North", "0002"));
        var teacher = await AddStaffAsync(school.Id, UserType.Teacher, await MainCampusIdAsync(school.Id));
        var ofNorth = await AddStaffAsync(school.Id, UserType.Staff, await CampusIdAsync(school.Id, "North"));
        await AddStaffAsync(school.Id, UserType.Student, await MainCampusIdAsync(school.Id));
        var other = await SetUpSchoolAsync("Officer List Other", "officer-list-other.localhost");
        await AddStaffAsync(other.Id, UserType.Teacher, await MainCampusIdAsync(other.Id));
        var main = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "admin2@officer-list.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var onMain = await TestApp.SendAsync<IReadOnlyList<EnquiryOfficerDto>>(new GetEnquiryOfficersQuery { CampusId = main });
        var everywhere = await TestApp.SendAsync<IReadOnlyList<EnquiryOfficerDto>>(new GetEnquiryOfficersQuery());

        onMain.Select(o => o.Id).ShouldBe([teacher.PublicId]);
        everywhere.Select(o => o.Id).ShouldBe([teacher.PublicId, ofNorth.PublicId], ignoreOrder: true);
    }

    [Test]
    public async Task ShouldRefuseTheOfficerListWithoutTheViewRight()
    {
        var school = await SetUpSchoolAsync("Officer List Denied", "officer-list-denied.localhost");
        await TestApp.RunAsUserAsync(school.Id, "clerk@officer-list-denied.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<EnquiryOfficerDto>>(new GetEnquiryOfficersQuery()));
    }

    [Test]
    public async Task ShouldFindAnEnquiryByItsCodeAndNameItsCampus()
    {
        var school = await SetUpSchoolAsync("Code Search", "code-search.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(Enquiry(campus, "First Child", "+15555561001"));
        var second = await TestApp.SendAsync<Guid>(Enquiry(campus, "Second Child", "+15555561002"));
        var code = (await ListedAsync(second)).Code;

        var found = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { Search = code.ToLowerInvariant() });

        found.Select(e => e.Id).ShouldBe([second]);
        found.Single().CampusName.ShouldNotBeNullOrWhiteSpace();
    }

    private static CreateAdmissionEnquiryCommand Enquiry(Guid campus, string childName, string phone) => new()
    {
        CampusId = campus,
        Level = ClassLevel.Class1,
        Channel = EnquiryChannel.Phone,
        DateOfBirth = Today.AddYears(-8),
        ChildName = childName,
        ParentName = "Test Parent",
        Phone = phone,
    };

    private static async Task<AdmissionEnquiryDto> ListedAsync(Guid id)
    {
        var list = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery());
        return list.Single(e => e.Id == id);
    }

    /// <summary>A person of the school, assigned to one campus, so that the campus check can pass.</summary>
    private static async Task<UserDetails> AddStaffAsync(int schoolId, UserType type, int campusId)
    {
        var person = UserDetails.Create(schoolId, "Staff", null, type.ToString(), type, null);
        await TestApp.AddAsync(person);
        await TestApp.AddAsync(UserCampus.Create(schoolId, person.Id, campusId));
        return person;
    }

    /// <summary>A school with the Admissions module and an administrator who may act on every campus.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Admissions]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<int> MainCampusIdAsync(int schoolId) => await TestApp.MainCampusIdAsync(schoolId);

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId) => await CampusPublicIdAsync(schoolId, null);

    private static async Task<int> CampusIdAsync(int schoolId, string name)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Name == name).Select(c => c.Id).SingleAsync();
    }

    /// <summary>The public id of a named campus, or of the main campus when <paramref name="name"/> is null.</summary>
    private static async Task<Guid> CampusPublicIdAsync(int schoolId, string? name)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campuses = context.Campuses.Where(c => c.SchoolId == schoolId);
        return name is null
            ? await campuses.Where(c => c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync()
            : await campuses.Where(c => c.Name == name).Select(c => c.PublicId).SingleAsync();
    }
}
