using System.Net;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Overview.Queries.GetSchoolOverview;
using EducationPortal.Application.Overview.Queries.GetSchoolTrends;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Overview;

/// <summary>The school dashboard's campus summary and trends (EDP-85): real counts, and every denial case.</summary>
public class SchoolOverviewTests : TestBase
{
    [TestCase("/api/Overview/school")]
    [TestCase("/api/Overview/school/trends")]
    public async Task ShouldAnswer401ToAnAnonymousRequest(string url)
    {
        await TestApp.AddSchoolAsync("Overview Anonymous", "overview-anonymous.localhost");

        using var response = await TestHttp.CreateDevelopmentSession("overview-anonymous.localhost").GetAsync(url);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldCountTheSchoolsOwnCampusesAndNotAnotherSchools()
    {
        var school = await SetUpSchoolAsync("Overview One", "overview-one.localhost");
        await AddStudentAsync(school.Id, "admin@overview-one.localhost");
        var other = await SetUpSchoolAsync("Overview Two", "overview-two.localhost");
        await AddStudentAsync(other.Id, "admin@overview-two.localhost");
        await SignInAdministratorAsync(school.Id, "second@overview-one.localhost");

        var overview = await TestApp.SendAsync<SchoolOverviewDto>(new GetSchoolOverviewQuery());

        var campus = overview.Campuses.ShouldHaveSingleItem();
        campus.CampusId.ShouldBe(await TestApp.MainCampusPublicIdAsync(school.Id));
        campus.Students.ShouldBe(1);
        campus.Staff.ShouldBe(0);
        campus.Enrolments.ShouldBe(0);

        var trends = await TestApp.SendAsync<SchoolTrendsDto>(new GetSchoolTrendsQuery());
        trends.Enrolments.ShouldNotBeNull().Count.ShouldBe(GetSchoolTrendsQueryHandler.Months);
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsCampus()
    {
        var school = await SetUpSchoolAsync("Overview Mine", "overview-mine.localhost");
        var other = await SetUpSchoolAsync("Overview Theirs", "overview-theirs.localhost");
        var theirCampus = await TestApp.MainCampusPublicIdAsync(other.Id);
        await SignInAdministratorAsync(school.Id, "second@overview-mine.localhost");

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<SchoolOverviewDto>(new GetSchoolOverviewQuery { CampusId = theirCampus }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<SchoolTrendsDto>(new GetSchoolTrendsQuery { CampusId = theirCampus }));
    }

    [Test]
    public async Task ShouldLeaveOutCountsOfModulesTheSchoolDoesNotHaveAndOfRightsTheUserLacks()
    {
        var school = await SetUpSchoolAsync("Overview Rights", "overview-rights.localhost");
        var userId = await TestApp.RunAsUserAsync(school.Id, "viewer@overview-rights.localhost", TestApp.AdministratorPassword, []);
        await GiveCampusViewRightAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        var overview = await TestApp.SendAsync<SchoolOverviewDto>(new GetSchoolOverviewQuery());

        var campus = overview.Campuses.ShouldHaveSingleItem();
        campus.Students.ShouldBeNull();
        campus.Staff.ShouldBeNull();
        var trends = await TestApp.SendAsync<SchoolTrendsDto>(new GetSchoolTrendsQuery());
        trends.Attendance.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAUserWithoutTheCampusViewRight()
    {
        var school = await SetUpSchoolAsync("Overview No Right", "overview-no-right.localhost");
        await TestApp.RunAsUserAsync(school.Id, "nobody@overview-no-right.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<SchoolOverviewDto>(new GetSchoolOverviewQuery()));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<SchoolTrendsDto>(new GetSchoolTrendsQuery()));
    }

    [Test]
    public async Task ShouldRefuseAnotherCampusOfTheSameSchool()
    {
        var school = await SetUpSchoolAsync("Overview Campus", "overview-campus.localhost");
        var secondCampus = await AddCampusAsync(school.Id);
        var userId = await TestApp.RunAsUserAsync(school.Id, "viewer@overview-campus.localhost", TestApp.AdministratorPassword, []);
        await GiveCampusViewRightAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<SchoolOverviewDto>(new GetSchoolOverviewQuery { CampusId = secondCampus }));
    }

    [Test]
    public async Task ShouldRefuseASchoolWhoseCampusModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Overview Off", "overview-off.localhost");
        await SignInAdministratorAsync(school.Id, "admin@overview-off.localhost");
        await SwitchCampusModuleOffAsync();

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<SchoolOverviewDto>(new GetSchoolOverviewQuery()));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<SchoolTrendsDto>(new GetSchoolTrendsQuery()));
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, []);
        return school;
    }

    private static async Task SignInAdministratorAsync(int schoolId, string email)
    {
        await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(schoolId);
    }

    private static async Task AddStudentAsync(int schoolId, string adminEmail)
    {
        await SignInAdministratorAsync(schoolId, adminEmail);
        var student = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = "Fake",
            LastName = "Student",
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
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = student, CampusIds = [await TestApp.MainCampusPublicIdAsync(schoolId)] });
    }

    private static async Task<Guid> AddCampusAsync(int schoolId)
    {
        using var scope = SetupScope(out var context);
        var campus = Campus.Create(schoolId, "Second Campus", "0002");
        context.Campuses.Add(campus);
        await context.SaveChangesAsync();
        return campus.PublicId;
    }

    /// <summary>Gives the account a role with the Campus View right on the main campus only, and makes it a person of the school.</summary>
    private static async Task GiveCampusViewRightAsync(int schoolId, string userId)
    {
        using var scope = SetupScope(out var context);
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Campus viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Campus);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: false, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Campus", null, "Viewer", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    private static async Task SwitchCampusModuleOffAsync()
    {
        using var scope = SetupScope(out var context);
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Campus);
        context.Entry(module).Property(m => m.IsActive).CurrentValue = false;
        await context.SaveChangesAsync();
    }

    private static IServiceScope SetupScope(out ApplicationDbContext context)
    {
        var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return scope;
    }
}
