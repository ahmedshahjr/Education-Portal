using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentDirectory;

/// <summary>
/// The student directory and a student's overview (EDP-30, T-006.3, first part). Covers the listing, the search, the overview
/// with its enrolments, and the denial cases: another school, the Students module off, and a user with no campus assigned.
/// Withdrawal and the Transfer Certificate are not in this part.
/// </summary>
public class StudentDirectoryTests : TestBase
{
    [Test]
    public async Task ShouldListEnrolledStudentsOnTheCampusAndFindThemByName()
    {
        var school = await SetUpSchoolAsync("Directory One", "directory-one.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        var sara = await AdmitAsync("Sara", "Ahmed");
        await EnrolAsync(ali, await ClassOfferingAsync(campus));

        var all = await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery());
        all.Select(s => s.Id).ShouldBe([ali]);
        all.Single().ClassApplied.ShouldBe("Class 1");

        var byName = await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery { Search = "KHA" });
        byName.Select(s => s.Id).ShouldBe([ali]);

        // A student who is admitted but not enrolled in any class is not in the directory yet.
        sara.ShouldNotBe(Guid.Empty);
        all.ShouldNotContain(s => s.Id == sara);
    }

    [Test]
    public async Task ShouldShowOneStudentsOverviewWithTheirEnrolment()
    {
        var school = await SetUpSchoolAsync("Directory Overview", "directory-overview.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        var offering = await ClassOfferingAsync(campus);
        await EnrolAsync(student, offering);

        var profile = await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(student));

        profile.FirstName.ShouldBe("Ali");
        profile.AdmissionDate.ShouldBe(DateOnly.FromDateTime(DateTime.UtcNow));
        profile.Enrolments.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            e => e.ClassOfferingId.ShouldBe(offering),
            e => e.CampusId.ShouldBe(campus),
            e => e.AcademicYear.ShouldBe("2026-27"));
    }

    [Test]
    public async Task ShouldNotShowOrListAnotherSchoolsStudent()
    {
        var two = await SetUpSchoolAsync("Directory Two", "directory-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var studentOfTwo = await AdmitAsync("Omar", "Farooq");
        await EnrolAsync(studentOfTwo, await ClassOfferingAsync(campusOfTwo));

        var one = await SetUpSchoolAsync("Directory Isolation", "directory-iso.localhost");
        TestApp.UseTenant(one.Id);

        (await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(studentOfTwo)));
    }

    [Test]
    public async Task ShouldRefuseTheDirectoryWhenTheStudentsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Directory Module Off", "directory-module-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@directory-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        // Students is a core module, on for every new school; the master switches it off for this test only.
        await SwitchModuleAsync(ModuleCode.Students, active: false);
        try
        {
            await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery()));
        }
        finally
        {
            await SwitchModuleAsync(ModuleCode.Students, active: true);
        }
    }

    [Test]
    public async Task ShouldRefuseTheDirectoryAndTheOverviewToAUserWithoutTheViewRight()
    {
        var school = await SetUpSchoolAsync("Directory No Right", "directory-no-right.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        await EnrolAsync(student, await ClassOfferingAsync(campus));

        // A signed-in person with no role: the Students View right is not held, so both reads are refused.
        await TestApp.RunAsUserAsync(school.Id, "clerk@directory-no-right.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery()));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(student)));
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

    private static async Task EnrolAsync(Guid student, Guid classOffering) =>
        await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = student, ClassOfferingId = classOffering });

    private static async Task<Guid> ClassOfferingAsync(Guid campus) =>
        await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 30,
            SeatsAvailable = 30,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });

    /// <summary>A school with the Students and Academic setup modules and an administrator who may act on every campus.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
