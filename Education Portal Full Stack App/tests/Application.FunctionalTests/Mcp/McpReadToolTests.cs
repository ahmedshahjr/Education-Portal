using System.Text.Json;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Mcp.Commands.CreateApiToken;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Application.FunctionalTests.StudentDirectory;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Mcp;

/// <summary>The read tools of the v1 catalog (docs/specs/mcp-v1-tool-catalog.md, EDP-104), called as an AI client does.</summary>
public class McpReadToolTests : TestBase
{
    private static readonly ModuleCode[] PaidModules =
        [ModuleCode.Admissions, ModuleCode.Attendance, ModuleCode.Timetable, ModuleCode.Lms, ModuleCode.Exams, ModuleCode.Fees];

    private static readonly McpScope[] AllReadScopes = [McpScope.Read, McpScope.StudentsRead, McpScope.FinanceRead];

    private const string GuardianPhone = "+15555550142";

    private static readonly string[] CatalogTools =
    [
        "get_admissions_summary", "get_attendance_summary", "get_fee_collection_summary", "get_school_summary",
        "get_student_overview", "list_academic_terms", "list_campuses", "list_enabled_modules", "list_exam_terms",
        "list_homework_assignments", "list_overdue_fee_summary", "list_sections", "list_timetable_slots", "search_students",
    ];

    [Test]
    public async Task ShouldOfferAndRunTheWholeCatalogForAnAdministrator()
    {
        var school = await OpenAsync("mcp-tools.localhost");
        var studentId = await AddStudentAsync(school);
        using var client = await ClientAsync(school, AllReadScopes);

        (await ToolNamesAsync(client)).ShouldBe(CatalogTools);
        foreach (var tool in CatalogTools.Except(["get_attendance_summary", "get_student_overview"]))
        {
            var (isError, body) = await CallAsync(client, tool);
            isError.ShouldBeFalse($"{tool}: {body.GetRawText()}");
        }

        var (failed, overview) = await CallAsync(client, "get_student_overview", new { studentId });
        failed.ShouldBeFalse(overview.GetRawText());
    }

    [Test]
    public async Task ShouldReturnOnlyMaskedPhonesAndNoForbiddenFields()
    {
        var school = await OpenAsync("mcp-pii.localhost");
        var studentId = await AddStudentAsync(school);
        using var client = await ClientAsync(school, AllReadScopes);

        var (_, found) = await CallAsync(client, "search_students", new { search = "Fake" });
        var (_, overview) = await CallAsync(client, "get_student_overview", new { studentId });

        found.GetProperty("total").GetInt32().ShouldBe(1);
        overview.GetProperty("guardianPhoneMasked").GetString().ShouldBe("**********42");
        foreach (var text in new[] { found.GetRawText(), overview.GetRawText() })
        {
            foreach (var forbidden in new[] { GuardianPhone, "Test Father", "1 Test Road", "Lahore", "Pakistani", "2015-04-01", "Female" })
            {
                text.ShouldNotContain(forbidden);
            }
        }
    }

    [Test]
    public async Task ShouldNotFindAStudentByTheGuardiansPhone()
    {
        var school = await OpenAsync("mcp-phone.localhost");
        await AddStudentAsync(school);
        using var client = await ClientAsync(school, AllReadScopes);

        var (_, found) = await CallAsync(client, "search_students", new { search = "555550142" });

        found.GetProperty("total").GetInt32().ShouldBe(0);
    }

    [Test]
    public async Task ShouldKeepStudentAndFeeToolsBehindTheirScopes()
    {
        var school = await OpenAsync("mcp-scope.localhost");
        using var client = await ClientAsync(school, [McpScope.Read]);

        var names = await ToolNamesAsync(client);
        var (isError, body) = await CallAsync(client, "search_students");

        names.ShouldNotContain("search_students");
        names.ShouldNotContain("list_overdue_fee_summary");
        isError.ShouldBeTrue();
        body.GetProperty("code").GetString().ShouldBe("FORBIDDEN");
    }

    [Test]
    public async Task ShouldRefuseAToolWhoseModuleIsOff()
    {
        var school = await McpFixtures.OpenSchoolAsync("Mcp Off", "mcp-off.localhost");
        await TestApp.SubscribeAsync(school.Id, []);
        using var client = await ClientAsync(school, AllReadScopes);

        var names = await ToolNamesAsync(client);
        var (isError, body) = await CallAsync(client, "list_exam_terms");

        names.ShouldNotContain("list_exam_terms");
        isError.ShouldBeTrue();
        body.GetProperty("code").GetString().ShouldBe("MODULE_NOT_ENABLED");
    }

    [Test]
    public async Task ShouldOfferAStaffMemberOnlyWhatTheirRightsAllow()
    {
        var school = await OpenAsync("mcp-rights.localhost");
        await McpFixtures.RunAsStaffAsync(school, ModuleCode.Campus, view: true);
        using var client = await ClientAsync(school, AllReadScopes, password: TestApp.DefaultUserPassword);

        var names = await ToolNamesAsync(client);
        var (isError, body) = await CallAsync(client, "list_exam_terms");

        names.ShouldBe(["get_school_summary", "list_campuses", "list_enabled_modules"]);
        isError.ShouldBeTrue();
        body.GetProperty("code").GetString().ShouldBe("FORBIDDEN");
    }

    [Test]
    public async Task ShouldListOnlyTheCampusesOfTheOwnerAndTheToken()
    {
        var school = await OpenAsync("mcp-campus.localhost");
        var (_, second) = await McpFixtures.AddCampusAsync(school, "Second Campus");
        using var limited = await ClientAsync(school, AllReadScopes, campusIds: [second]);
        await McpFixtures.RunAsStaffAsync(school, ModuleCode.Campus, view: true);
        using var staff = await ClientAsync(school, [McpScope.Read], password: TestApp.DefaultUserPassword);

        var (_, byToken) = await CallAsync(limited, "list_campuses");
        var (_, byOwner) = await CallAsync(staff, "list_campuses");
        var (refused, body) = await CallAsync(limited, "list_exam_terms", new { campusId = school.CampusId });

        byToken.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ShouldBe([second]);
        byOwner.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ShouldBe([school.CampusId]);
        refused.ShouldBeTrue();
        body.GetProperty("code").GetString().ShouldBe("FORBIDDEN");
    }

    [Test]
    public async Task ShouldNotReachAnotherSchoolsStudent()
    {
        var other = await OpenAsync("mcp-theirs.localhost");
        var studentId = await AddStudentAsync(other);
        var school = await OpenAsync("mcp-mine.localhost");
        using var client = await ClientAsync(school, AllReadScopes);

        var (isError, body) = await CallAsync(client, "get_student_overview", new { studentId });
        var (_, found) = await CallAsync(client, "search_students");

        isError.ShouldBeTrue();
        body.GetProperty("code").GetString().ShouldBe("NOT_FOUND");
        found.GetProperty("total").GetInt32().ShouldBe(0);
    }

    [TestCase("list_campuses", """{"page":0}""", "page")]
    [TestCase("list_campuses", """{"pageSize":51}""", "pageSize")]
    [TestCase("list_campuses", """{"pageSize":"5"}""", "pageSize")]
    [TestCase("list_campuses", """{"schoolId":"x"}""", "schoolId")]
    [TestCase("search_students", """{"pageSize":26}""", "pageSize")]
    [TestCase("get_student_overview", "{}", "studentId")]
    public async Task ShouldRefuseBadArguments(string tool, string arguments, string field)
    {
        var school = await OpenAsync("mcp-input.localhost");
        using var client = await ClientAsync(school, AllReadScopes);

        var (isError, body) = await CallAsync(client, tool, JsonDocument.Parse(arguments).RootElement);

        isError.ShouldBeTrue();
        body.GetProperty("code").GetString().ShouldBe("VALIDATION_FAILED");
        body.GetProperty("fields").EnumerateArray().Select(f => f.GetString()).ShouldBe([field]);
    }

    [Test]
    public async Task ShouldAcceptTheLargestPageAndAnswerAPageBeyondTheEndWithNothing()
    {
        var school = await OpenAsync("mcp-pages.localhost");
        using var client = await ClientAsync(school, AllReadScopes);

        var (largestFailed, _) = await CallAsync(client, "list_campuses", new { pageSize = 50 });
        var (_, beyond) = await CallAsync(client, "list_campuses", new { page = int.MaxValue, pageSize = 50 });

        largestFailed.ShouldBeFalse();
        beyond.GetProperty("items").GetArrayLength().ShouldBe(0);
        beyond.GetProperty("total").GetInt32().ShouldBe(1);
    }

    [Test]
    public async Task ShouldStillListAnAssignmentWhoseTeacherHasLeft()
    {
        var school = await OpenAsync("mcp-left-teacher.localhost");
        McpFixtures.AsAdministrator(school);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var course = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(course);
        await TestApp.SendAsync<Guid>(new PublishAssignmentCommand
        {
            CourseId = course.PublicId,
            CampusId = school.CampusId,
            Title = "Fractions worksheet",
            Instructions = "Solve questions 1 to 10.",
            PublishedAt = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.Zero),
            DueAt = new DateTimeOffset(2026, 12, 24, 9, 0, 0, TimeSpan.Zero),
            SubmissionMode = AssignmentSubmissionMode.DigitalUpload,
        });
        using (var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope())
        {
            TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var person = await context.UserDetails.SingleAsync(u => u.PublicId == teacher.PublicId);
            person.Delete(DateTimeOffset.UtcNow, "test");
            await context.SaveChangesAsync();
        }
        using var client = await ClientAsync(school, AllReadScopes);

        var (isError, body) = await CallAsync(client, "list_homework_assignments");

        isError.ShouldBeFalse(body.GetRawText());
    }

    [Test]
    public async Task ShouldNotListAnAssignmentOfADeletedCampus()
    {
        var school = await OpenAsync("mcp-deleted-campus.localhost");
        var (campusRowId, campusPublicId) = await McpFixtures.AddCampusAsync(school, "Old Campus");
        McpFixtures.AsAdministrator(school);
        TestApp.UseTenant(school.Id);
        var offering = ClassOffering.Create(school.Id, campusRowId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var course = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusRowId);
        await TestApp.AddAsync(course);
        await TestApp.SendAsync<Guid>(new PublishAssignmentCommand
        {
            CourseId = course.PublicId,
            CampusId = campusPublicId,
            Title = "Fractions worksheet",
            Instructions = "Solve questions 1 to 10.",
            PublishedAt = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.Zero),
            DueAt = new DateTimeOffset(2026, 12, 24, 9, 0, 0, TimeSpan.Zero),
            SubmissionMode = AssignmentSubmissionMode.DigitalUpload,
        });
        using (var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope())
        {
            TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var campus = await context.Campuses.SingleAsync(c => c.PublicId == campusPublicId);
            campus.Delete(DateTimeOffset.UtcNow, "test");
            await context.SaveChangesAsync();
        }
        using var client = await ClientAsync(school, AllReadScopes);

        var (isError, body) = await CallAsync(client, "list_homework_assignments");

        isError.ShouldBeFalse(body.GetRawText());
        body.GetProperty("total").GetInt32().ShouldBe(0);
    }

    private static async Task<McpFixtures.School> OpenAsync(string domain)
    {
        var school = await McpFixtures.OpenSchoolAsync(domain, domain);
        await TestApp.SubscribeAsync(school.Id, PaidModules);
        return school;
    }

    private static async Task<Guid> AddStudentAsync(McpFixtures.School school)
    {
        McpFixtures.AsAdministrator(school);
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
            GuardianPhone = GuardianPhone,
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = student, CampusIds = [school.CampusId] });
        await StudentDirectoryTests.EnrolAsync(student, await StudentDirectoryTests.ClassOfferingAsync(school.CampusId));
        return student;
    }

    private static async Task<HttpSession> ClientAsync(
        McpFixtures.School school,
        IReadOnlyList<McpScope> scopes,
        string? password = null,
        IReadOnlyList<Guid>? campusIds = null)
    {
        var token = await TestApp.SendAsync<CreatedApiTokenDto>(new CreateApiTokenCommand
        {
            Name = "Client",
            Scopes = scopes,
            CampusIds = campusIds ?? [],
            CurrentPassword = password ?? TestApp.AdministratorPassword,
        });
        return McpClientSession.Create(school.Domain!, token.Token);
    }

    private static async Task<List<string?>> ToolNamesAsync(HttpSession client) =>
        (await client.ResultAsync("tools/list")).GetProperty("tools").EnumerateArray()
            .Select(t => t.GetProperty("name").GetString()).ToList();

    private static async Task<(bool IsError, JsonElement Body)> CallAsync(HttpSession client, string tool, object? arguments = null)
    {
        var result = await client.ResultAsync("tools/call", new { name = tool, arguments = arguments ?? new { } });
        var isError = result.TryGetProperty("isError", out var flag) && flag.GetBoolean();
        return (isError, result.GetProperty("structuredContent").Clone());
    }
}
