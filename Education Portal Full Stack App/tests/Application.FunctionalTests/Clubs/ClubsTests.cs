using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.FunctionalTests.Clubs;

/// <summary>
/// Co-curricular clubs, their rosters and student achievements (Academic setup module, EDP-62). A student joins a club only
/// from a campus the student is assigned to, a club has a fixed number of seats, another school never reads or changes a club,
/// and every request is refused while the module is off (AGENTS.md section 2).
/// </summary>
public class ClubsTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string OtherSchoolDomain = "school2.localhost";
    private const string AdminEmail = "admin@school1.local";
    private const string OtherAdminEmail = "admin@school2.local";

    [Test]
    public async Task ShouldManageClubsRostersAndAchievementsOnACampus()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var advisor = await CreatePersonAsync(admin, "Teacher", "Saad", "Teacher");
        var studentId = await CreateStudentAsync(admin, "Ali", "Khan");
        (await admin.PutAsync($"/api/UserDetails/{studentId}/campuses", new { campusIds = new[] { campus } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var club = await CreateAsync(admin, "/api/Clubs", Club("Robotics", campus, advisor, capacity: 1));
        (await admin.PostAsync("/api/Clubs", Club("Robotics", campus, advisor, capacity: 5))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var achievement = await admin.PostAsync("/api/StudentAchievements", new
        {
            studentId,
            campusId = campus,
            clubId = club,
            category = nameof(AchievementCategory.Academic),
            title = "First place in the regional robotics contest",
            achievedOn = "2026-11-02",
            remarks = "Team of three.",
        });
        achievement.StatusCode.ShouldBe(HttpStatusCode.OK, await achievement.Content.ReadAsStringAsync());

        var detail = await ReadJsonAsync(admin, $"/api/Clubs/{club}");
        detail.GetProperty("club").GetProperty("members").GetInt32().ShouldBe(1);
        detail.GetProperty("members").EnumerateArray().Single().GetProperty("name").GetString().ShouldBe("Ali Khan");
        detail.GetProperty("achievements").EnumerateArray().Single().GetProperty("title").GetString().ShouldBe("First place in the regional robotics contest");

        // A full club refuses a second student, and a capacity below the roster is refused.
        var secondId = await CreateStudentAsync(admin, "Sara", "Ahmed");
        (await admin.PutAsync($"/api/UserDetails/{secondId}/campuses", new { campusIds = new[] { campus } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId = secondId })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.PutAsync($"/api/Clubs/{club}", Club("Robotics", campus, advisor, capacity: 0))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // Deactivating keeps the club and its history; it takes no new members.
        (await admin.PutAsync($"/api/Clubs/{club}", Club("Robotics", campus, advisor, capacity: 3, isActive: false))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadJsonAsync(admin, "/api/Clubs")).GetArrayLength().ShouldBe(0);
        (await ReadJsonAsync(admin, "/api/Clubs?includeInactive=true")).GetArrayLength().ShouldBe(1);

        (await admin.DeleteAsync($"/api/Clubs/{club}/members/{studentId}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadJsonAsync(admin, $"/api/Clubs/{club}")).GetProperty("club").GetProperty("members").GetInt32().ShouldBe(0);

        (await TestApp.FindAuditEventsAsync(TestApp.GetUserId()!)).ShouldContain(e => e.EventType == SecurityAuditEventType.ClubChanged);
    }

    [Test]
    public async Task ShouldRefuseAStudentWhoIsNotOnTheClubsCampus()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var advisor = await CreatePersonAsync(admin, "Teacher", "Saad", "Teacher");
        var studentId = await CreateStudentAsync(admin, "Ali", "Khan");
        var club = await CreateAsync(admin, "/api/Clubs", Club("Debate", campus, advisor, capacity: 10));

        // The student is not assigned to the campus, so joining is refused and so is logging an achievement there.
        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.PostAsync("/api/StudentAchievements", new
        {
            studentId,
            campusId = campus,
            category = nameof(AchievementCategory.Sports),
            title = "Relay champion",
            achievedOn = "2026-11-02",
        })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldNeverLetAnotherSchoolReadOrChangeClubs()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var campusOne = await MainCampusAsync(adminOne);
        var advisor = await CreatePersonAsync(adminOne, "Teacher", "Saad", "Teacher");
        var club = await CreateAsync(adminOne, "/api/Clubs", Club("Art", campusOne, advisor, capacity: 10));

        (await ReadJsonAsync(adminTwo, "/api/Clubs")).GetArrayLength().ShouldBe(0);
        (await adminTwo.GetAsync($"/api/Clubs/{club}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await adminTwo.PutAsync($"/api/Clubs/{club}", Club("Stolen", campusOne, advisor, capacity: 10))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await adminTwo.GetAsync($"/api/Clubs?schoolId={one.PublicId}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldRefuseEveryRequestWhenTheAcademicSetupModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        using var master = TestHttp.CreateDevelopmentSession();
        (await master.SignInAsync(TestApp.AdministratorEmail, TestApp.AdministratorPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await master.PutAsync($"/api/Modules/{ModuleCode.AcademicSetup}", new
        {
            name = "Academic setup",
            description = "Academic years, classes, courses and enrolments.",
            isCore = true,
            isActive = false,
            sortOrder = 30,
        })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await admin.GetAsync("/api/Clubs")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PostAsync("/api/Clubs", Club("Robotics", Guid.NewGuid(), Guid.NewGuid(), capacity: 5))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static object Club(string name, Guid campus, Guid advisor, int capacity, bool isActive = true) => new
    {
        campusId = campus,
        name,
        category = nameof(ClubCategory.Robotics),
        advisorId = advisor,
        capacity,
        schedule = "Thursdays 14:00",
        isActive,
    };

    private static async Task<Guid> CreatePersonAsync(HttpSession admin, string firstName, string lastName, string userType)
    {
        using var response = await admin.PostAsync("/api/UserDetails", new { firstName, lastName, userType });
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    /// <summary>Admits a student (the admission creates the person and the student profile) and returns the person's id, which is the student id the API takes.</summary>
    private static async Task<Guid> CreateStudentAsync(HttpSession admin, string firstName, string lastName)
    {
        using var response = await admin.PostAsync("/api/StudentAdmissions", new
        {
            firstName,
            lastName,
            dateOfBirth = "2014-05-01",
            gender = "Male",
            fatherName = "Usman Khan",
            nationality = "Pakistani",
            address = "House 1, Street 2",
            city = "Lahore",
            classApplied = "Class 5",
            guardianPhone = "+923001234567",
            admissionDate = "2026-01-15",
        });
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private static async Task<Guid> CreateAsync(HttpSession admin, string path, object body)
    {
        using var response = await admin.PostAsync(path, body);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private static async Task<Guid> MainCampusAsync(HttpSession admin) =>
        (await ReadJsonAsync(admin, "/api/Campuses")).EnumerateArray()
            .Single(c => c.GetProperty("kind").GetString() == nameof(CampusKind.Main))
            .GetProperty("id").GetGuid();

    private static async Task<JsonElement> ReadJsonAsync(HttpSession session, string path)
    {
        using var response = await session.GetAsync(path);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, path);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    private static async Task<HttpSession> SignInToSchoolAsync(int schoolId, string domain, string email)
    {
        await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }
}
