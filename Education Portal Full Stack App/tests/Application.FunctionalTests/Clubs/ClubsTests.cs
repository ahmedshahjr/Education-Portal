using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Jobs;

namespace EducationPortal.Application.FunctionalTests.Clubs;

/// <summary>
/// Clubs, their rosters and student achievements (Academic setup module, EDP-62, on the Club model of EDP-64). A student joins a club
/// only from a campus the student is assigned to, a student is on a roster once, another school never reads a club, and every
/// request is refused while the module is off (AGENTS.md section 2).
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
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Clubs]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var studentId = await CreateStudentAsync(admin, "Ali", "Khan");
        (await admin.PutAsync($"/api/UserDetails/{studentId}/campuses", new { campusIds = new[] { campus } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var club = await CreateAsync(admin, "/api/Clubs", Club("Robotics", campus));
        (await admin.PostAsync("/api/Clubs", Club("Robotics", campus))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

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

        // The student's own profile (Student 360) shows the achievement too, named after the club it came from.
        var profile = await ReadJsonAsync(admin, $"/api/Students/{studentId}");
        var logged = profile.GetProperty("achievements").EnumerateArray().Single();
        logged.GetProperty("title").GetString().ShouldBe("First place in the regional robotics contest");
        logged.GetProperty("clubId").GetGuid().ShouldBe(club);

        (await admin.DeleteAsync($"/api/Clubs/{club}/members/{studentId}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadJsonAsync(admin, $"/api/Clubs/{club}")).GetProperty("club").GetProperty("members").GetInt32().ShouldBe(0);

        (await TestApp.FindAuditEventsAsync(TestApp.GetUserId()!)).ShouldContain(e => e.EventType == SecurityAuditEventType.ClubChanged);
    }

    [Test]
    public async Task ShouldRefuseAStudentWhoIsNotOnTheClubsCampus()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Clubs]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var studentId = await CreateStudentAsync(admin, "Ali", "Khan");
        var club = await CreateAsync(admin, "/api/Clubs", Club("Debate", campus));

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
    public async Task ShouldRefuseAStudentWhenTheClubHasNoFreeSeats()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Clubs]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var first = await CreateStudentAsync(admin, "Ali", "Khan");
        var second = await CreateStudentAsync(admin, "Sara", "Khan");
        (await admin.PutAsync($"/api/UserDetails/{first}/campuses", new { campusIds = new[] { campus } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PutAsync($"/api/UserDetails/{second}/campuses", new { campusIds = new[] { campus } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var club = await CreateAsync(admin, "/api/Clubs", Club("Chess", campus, seatCapacity: 1));

        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId = first })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId = second })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var detail = await ReadJsonAsync(admin, $"/api/Clubs/{club}");
        detail.GetProperty("club").GetProperty("members").GetInt32().ShouldBe(1);
        detail.GetProperty("club").GetProperty("seatCapacity").GetInt32().ShouldBe(1);
    }

    [Test]
    public async Task ShouldRefuseAClubWhoseSeatCapacityIsOutsideTheAllowedRange()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Clubs]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        (await admin.PostAsync("/api/Clubs", Club("Zero", campus, seatCapacity: 0))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.PostAsync("/api/Clubs", Club("Huge", campus, seatCapacity: 1001))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldKeepTheRosterWithinSeatsAndLetAnInactiveClubTakeNoNewMembers()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Clubs]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var first = await CreateStudentAsync(admin, "Ali", "Khan");
        var second = await CreateStudentAsync(admin, "Sara", "Khan");
        var third = await CreateStudentAsync(admin, "Omar", "Khan");
        foreach (var student in new[] { first, second, third })
        {
            (await admin.PutAsync($"/api/UserDetails/{student}/campuses", new { campusIds = new[] { campus } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        var club = await CreateAsync(admin, "/api/Clubs", Club("Music", campus, seatCapacity: 3));
        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId = first })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId = second })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Seats may not fall below the two members on the roster.
        (await admin.PutAsync($"/api/Clubs/{club}", UpdatePayload("Music", seatCapacity: 1))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.PutAsync($"/api/Clubs/{club}", UpdatePayload("Music and Art", seatCapacity: 2, category: "Arts"))).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // An inactive club keeps its roster but takes no new members, and the list can show only the active ones.
        (await admin.PostAsync($"/api/Clubs/{club}/status", new { isActive = false })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId = third })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var inactive = await ReadJsonAsync(admin, "/api/Clubs?isActive=false");
        inactive.EnumerateArray().Single().GetProperty("isActive").GetBoolean().ShouldBeFalse();
        (await ReadJsonAsync(admin, "/api/Clubs?isActive=true")).GetArrayLength().ShouldBe(0);

        // Reactivated, the club takes the student again once a seat is free (the club has two seats, both taken).
        (await admin.PostAsync($"/api/Clubs/{club}/status", new { isActive = true })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId = third })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.DeleteAsync($"/api/Clubs/{club}/members/{second}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PostAsync($"/api/Clubs/{club}/members", new { studentId = third })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadJsonAsync(admin, $"/api/Clubs/{club}")).GetProperty("club").GetProperty("members").GetInt32().ShouldBe(2);
    }

    [Test]
    public async Task ShouldAcceptAStaffMemberOfTheCampusAsFacultyAdvisorAndRefuseAnyoneElse()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll, ModuleCode.Staff, ModuleCode.Clubs]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var student = await CreateStudentAsync(admin, "Ali", "Khan");

        // A student is not a staff member, so the club refuses the student as advisor.
        (await admin.PostAsync("/api/Clubs", new { campusId = campus, name = "Garden", seatCapacity = 10, category = "Service", facultyAdvisorId = student }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // A teacher onboarded on the campus is a valid advisor, and the club shows the advisor's name.
        var teacher = await CreatePersonAsync(admin, "Hina", "Malik", "Teacher");
        var staff = await admin.PostAsync("/api/StaffProfiles", new
        {
            userDetailsId = teacher,
            campusId = campus,
            track = "Teaching",
            contractType = "Permanent",
            dateOfBirth = "1990-05-01",
            joiningDate = "2026-08-01",
            highestQualification = "MSc Mathematics",
            maxWeeklyPeriods = 24,
            substituteEligible = true,
        });
        staff.StatusCode.ShouldBe(HttpStatusCode.OK, await staff.Content.ReadAsStringAsync());
        var staffId = JsonDocument.Parse(await staff.Content.ReadAsStringAsync()).RootElement.GetGuid();

        var club = await CreateAsync(admin, "/api/Clubs", new { campusId = campus, name = "Garden", seatCapacity = 10, category = "Service", facultyAdvisorId = staffId });
        var listed = (await ReadJsonAsync(admin, "/api/Clubs")).EnumerateArray().Single(c => c.GetProperty("id").GetGuid() == club);
        listed.GetProperty("facultyAdvisorName").GetString().ShouldBe("Hina Malik");
        listed.GetProperty("category").GetString().ShouldBe("Service");
    }

    [Test]
    public async Task ShouldDeleteTheAchievementsOfAClosedYearFiveYearsAfterItEndedAndKeepTheRest()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Clubs]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var studentId = await CreateStudentAsync(admin, "Ali", "Khan");
        (await admin.PutAsync($"/api/UserDetails/{studentId}/campuses", new { campusIds = new[] { campus } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await LogAchievementAsync(admin, studentId, campus, "2020-06-01", "Old medal");
        await LogAchievementAsync(admin, studentId, campus, "2026-10-01", "Recent medal");

        TestApp.UseTenant(school.Id);
        var closed = AcademicYear.Create(school.Id, "2019-20", new DateOnly(2019, 8, 1), new DateOnly(2020, 7, 31));
        closed.SetStatus(AcademicYearStatus.Closed);
        await TestApp.AddAsync(closed);
        await TestApp.AddAsync(AcademicYear.Create(school.Id, "2026-27", new DateOnly(2026, 8, 1), new DateOnly(2027, 7, 31)));

        // One day short of five years after the closed year ended, nothing is removed.
        (await StudentAchievementRetentionJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, new DateOnly(2025, 7, 30), StudentAchievementRetentionOptions.DefaultRetentionYears, CancellationToken.None)).ShouldBe(0);

        (await StudentAchievementRetentionJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, new DateOnly(2025, 7, 31), StudentAchievementRetentionOptions.DefaultRetentionYears, CancellationToken.None)).ShouldBe(1);

        var profile = await ReadJsonAsync(admin, $"/api/Students/{studentId}");
        profile.GetProperty("achievements").EnumerateArray().Select(a => a.GetProperty("title").GetString()).ShouldBe(["Recent medal"]);
    }

    private static async Task LogAchievementAsync(HttpSession admin, Guid studentId, Guid campus, string achievedOn, string title)
    {
        using var response = await admin.PostAsync("/api/StudentAchievements", new
        {
            studentId,
            campusId = campus,
            category = nameof(AchievementCategory.Sports),
            title,
            achievedOn,
        });
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
    }

    private static object UpdatePayload(string name, int seatCapacity, string category = "Other") =>
        new { name, description = (string?)null, category, schedule = "Thursdays 3pm", seatCapacity, facultyAdvisorId = (Guid?)null };

    [Test]
    public async Task ShouldNeverLetAnotherSchoolReadOrChangeClubs()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Clubs]);
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Clubs]);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var campusOne = await MainCampusAsync(adminOne);
        var club = await CreateAsync(adminOne, "/api/Clubs", Club("Art", campusOne));

        (await ReadJsonAsync(adminTwo, "/api/Clubs")).GetArrayLength().ShouldBe(0);
        (await adminTwo.GetAsync($"/api/Clubs/{club}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await adminTwo.PostAsync($"/api/Clubs/{club}/members", new { studentId = Guid.NewGuid() })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await adminTwo.GetAsync($"/api/Clubs?schoolId={one.PublicId}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldRefuseEveryRequestWhenTheAcademicSetupModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Clubs]);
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
        (await admin.PostAsync("/api/Clubs", Club("Robotics", Guid.NewGuid()))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task ShouldRefuseTheStaffClubScreensWhenTheClubsModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        (await admin.GetAsync("/api/Clubs")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PostAsync("/api/Clubs", Club("Robotics", campus))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static object Club(string name, Guid campus, int seatCapacity = 30) => new { campusId = campus, name, description = "Meets on Thursdays.", seatCapacity };

    /// <summary>Admits a student (the admission creates the person and the student profile) and returns the person's id, which is the student id the API takes.</summary>
    /// <summary>Adds a person (a teacher or other staff member) to the school and returns the person's id.</summary>
    private static async Task<Guid> CreatePersonAsync(HttpSession admin, string firstName, string lastName, string userType)
    {
        using var response = await admin.PostAsync("/api/UserDetails", new { firstName, lastName, userType });
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetGuid();
    }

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
