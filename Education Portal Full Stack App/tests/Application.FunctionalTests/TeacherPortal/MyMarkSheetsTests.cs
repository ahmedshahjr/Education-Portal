using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Exams.Commands.CreateExamPaper;
using EducationPortal.Application.Exams.Commands.CreateExamTerm;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.TeacherPortal.Queries.GetMyMarkSheets;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.TeacherPortal;

/// <summary>
/// My mark sheets (EDP-63): a teacher sees the mark sheets of their own courses only. An account with no linked person sees none,
/// another school's sheets never show, and the Exams module must be on.
/// </summary>
public class MyMarkSheetsTests : TestBase
{
    private const string Domain = "my-mark-sheets.localhost";

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Test]
    public async Task ShouldListOnlyTheMarkSheetsOfTheCoursesThePersonTeaches()
    {
        var school = await TestApp.AddSchoolAsync("My Mark Sheets School", Domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Exams, ModuleCode.AcademicSetup, ModuleCode.Students]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var sara = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        var omar = UserDetails.Create(school.Id, "Omar", null, "Khan", UserType.Teacher, null);
        await TestApp.AddAsync(sara);
        await TestApp.AddAsync(omar);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var math = Course.Create(school.Id, offering.Id, "Math", sara.Id, campusId);
        var science = Course.Create(school.Id, offering.Id, "Science", omar.Id, campusId);
        await TestApp.AddAsync(math);
        await TestApp.AddAsync(science);
        var scale = GradingScale.Create(school.Id, "Standard", [new GradeBand(0m, 39.99m, "F", 0m), new GradeBand(40m, 100m, "A", 4m)]);
        await TestApp.AddAsync(scale);

        var adminId = await TestApp.RunAsUserAsync(school.Id, $"admin@{Domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, adminId, [Roles.Administrator]);
        var termId = await TestApp.SendAsync<Guid>(new CreateExamTermCommand
        {
            CampusId = await CampusPublicIdAsync(campusId),
            Name = "Mid Term",
            AcademicYear = "2026-27",
            GradingScaleId = scale.PublicId,
        });
        await CreatePaperAsync(math.PublicId, termId);
        await CreatePaperAsync(science.PublicId, termId);

        var saraAccount = await CreateAccountForPersonAsync(school.Id, sara.PublicId, $"sara@{Domain}");
        TestApp.RunAsExistingUser(school.Id, saraAccount, [Roles.Administrator]);

        var sheets = await TestApp.SendAsync<IReadOnlyList<MarkSheetSummaryDto>>(new GetMyMarkSheetsQuery());

        sheets.Select(s => (s.CourseName, s.Status)).ShouldBe([("Math", MarkSheetStatus.Draft)]);
    }

    [Test]
    public async Task ShouldHideTheMarkSheetsOfACampusTheUserIsNotAssignedTo()
    {
        var school = await TestApp.AddSchoolAsync("Campus Sheets School", "campus-sheets.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Exams, ModuleCode.AcademicSetup, ModuleCode.Students]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var sara = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        await TestApp.AddAsync(sara);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var math = Course.Create(school.Id, offering.Id, "Math", sara.Id, campusId);
        await TestApp.AddAsync(math);
        var scale = GradingScale.Create(school.Id, "Standard", [new GradeBand(0m, 39.99m, "F", 0m), new GradeBand(40m, 100m, "A", 4m)]);
        await TestApp.AddAsync(scale);

        var adminId = await TestApp.RunAsUserAsync(school.Id, "admin@campus-sheets.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, adminId, [Roles.Administrator]);
        var termId = await TestApp.SendAsync<Guid>(new CreateExamTermCommand
        {
            CampusId = await CampusPublicIdAsync(campusId),
            Name = "Mid Term",
            AcademicYear = "2026-27",
            GradingScaleId = scale.PublicId,
        });
        await CreatePaperAsync(math.PublicId, termId);

        // The teacher holds the Exams View right, but no campus is assigned to them: their own course's sheet stays hidden.
        var saraAccount = await CreateAccountForPersonAsync(school.Id, sara.PublicId, "sara@campus-sheets.localhost");
        await GrantExamsViewAsync(school.Id, saraAccount);
        TestApp.RunAsExistingUser(school.Id, saraAccount, []);

        var sheets = await TestApp.SendAsync<IReadOnlyList<MarkSheetSummaryDto>>(new GetMyMarkSheetsQuery());

        sheets.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldListNothingForAnAccountWithNoLinkedPerson()
    {
        var school = await TestApp.AddSchoolAsync("No Person Sheets School", "no-person-sheets.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Exams]);
        var accountId = await TestApp.RunAsUserAsync(school.Id, "admin@no-person-sheets.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, accountId, [Roles.Administrator]);

        var sheets = await TestApp.SendAsync<IReadOnlyList<MarkSheetSummaryDto>>(new GetMyMarkSheetsQuery());

        sheets.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheMarkSheetsToAnAccountWithoutTheViewRight()
    {
        var school = await TestApp.AddSchoolAsync("No Right Sheets School", "no-right-sheets.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Exams]);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var accountId = await CreateAccountForPersonAsync(school.Id, teacher.PublicId, "sara@no-right-sheets.localhost");

        // A signed-in account with no school role holds no right in the Exams module, so the request is refused.
        TestApp.RunAsExistingUser(school.Id, accountId, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<MarkSheetSummaryDto>>(new GetMyMarkSheetsQuery()));
    }

    [Test]
    public async Task ShouldRefuseTheMarkSheetsWhenTheExamsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("No Exams Sheets School", "no-exams-sheets.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        var accountId = await TestApp.RunAsUserAsync(school.Id, "admin@no-exams-sheets.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, accountId, [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<MarkSheetSummaryDto>>(new GetMyMarkSheetsQuery()));
    }

    private static async Task CreatePaperAsync(Guid courseId, Guid termId) =>
        await TestApp.SendAsync<Guid>(new CreateExamPaperCommand
        {
            ExamTermId = termId,
            CourseId = courseId,
            PaperDate = Today,
            MaximumMarks = 100m,
            PassingMarks = 40m,
            Weight = 20m,
        });

    /// <summary>Gives the account a role with the View right in the Exams module, on every campus.</summary>
    private static async Task GrantExamsViewAsync(int schoolId, string accountId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var role = SchoolRole.Create(schoolId, $"Exams viewer {Guid.NewGuid():N}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Exams);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, accountId, role.Id));
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> CampusPublicIdAsync(int campusId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }

    /// <summary>Creates the login account of a person of the school, as staff do, and returns its id.</summary>
    private static async Task<string> CreateAccountForPersonAsync(int schoolId, Guid person, string email)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var internalId = await context.UserDetails.Where(u => u.PublicId == person).Select(u => u.Id).SingleAsync();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var (result, userId) = await identity.CreatePersonAccountAsync(schoolId, internalId, email, TestApp.AdministratorPassword);
        result.Succeeded.ShouldBeTrue();
        return userId;
    }
}
