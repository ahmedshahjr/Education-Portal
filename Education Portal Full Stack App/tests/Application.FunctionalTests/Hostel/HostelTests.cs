using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Users;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPortal.Application.FunctionalTests.Hostel;

/// <summary>
/// Hostel buildings and rooms of a campus (Hostel module, EDP-72 slice 1). A building name is unique per campus, a room number
/// per building, and the bed capacity is at least one. Another school never reads or changes them, a person with rights on one
/// campus is refused on another, and every request is refused while the Hostel module is off for the school.
/// Minor-data parts (gender matching, roll call, guardian collection) are not built: the privacy review is pending.
/// </summary>
public class HostelTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string OtherSchoolDomain = "school2.localhost";
    private const string AdminEmail = "admin@school1.local";
    private const string OtherAdminEmail = "admin@school2.local";
    private const string PersonEmail = "warden@school1.local";

    [Test]
    public async Task ShouldAddAndListBuildingsAndRoomsOnACampus()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Hostel]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        var building = await CreateAsync(admin, "/api/Hostel/buildings", Building("Boys House", campus, SchoolGenderPolicy.BoysOnly));
        var buildings = await ReadJsonAsync(admin, $"/api/Hostel/buildings?campusId={campus}");
        var listed = buildings.EnumerateArray().Single();
        listed.GetProperty("id").GetGuid().ShouldBe(building);
        listed.GetProperty("name").GetString().ShouldBe("Boys House");
        listed.GetProperty("genderPolicy").GetString().ShouldBe(nameof(SchoolGenderPolicy.BoysOnly));

        var room = await CreateAsync(admin, $"/api/Hostel/buildings/{building}/rooms", Room(" b-101 ", beds: 4));
        var rooms = await ReadJsonAsync(admin, $"/api/Hostel/rooms?buildingId={building}");
        var listedRoom = rooms.EnumerateArray().Single();
        listedRoom.GetProperty("id").GetGuid().ShouldBe(room);
        listedRoom.GetProperty("buildingId").GetGuid().ShouldBe(building);
        listedRoom.GetProperty("roomNumber").GetString().ShouldBe("B-101");
        listedRoom.GetProperty("bedCapacity").GetInt32().ShouldBe(4);
    }

    [Test]
    public async Task ShouldRefuseDuplicateNamesAndNumbersAndRoomsWithoutBeds()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Hostel]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var building = await CreateAsync(admin, "/api/Hostel/buildings", Building("Girls House", campus, SchoolGenderPolicy.GirlsOnly));

        (await admin.PostAsync("/api/Hostel/buildings", Building("Girls House", campus, SchoolGenderPolicy.GirlsOnly))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await CreateAsync(admin, $"/api/Hostel/buildings/{building}/rooms", Room("G-1", beds: 2));
        (await admin.PostAsync($"/api/Hostel/buildings/{building}/rooms", Room("g-1", beds: 2))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.PostAsync($"/api/Hostel/buildings/{building}/rooms", Room("G-2", beds: 0))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.PostAsync($"/api/Hostel/buildings/{building}/rooms", Room("G-3", beds: -1))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldNeverLetAnotherSchoolReadOrChangeHostel()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Hostel]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Hostel]);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var campusOne = await MainCampusAsync(adminOne);
        var campusTwo = await MainCampusAsync(adminTwo);
        var buildingOne = await CreateAsync(adminOne, "/api/Hostel/buildings", Building("Hill House", campusOne, SchoolGenderPolicy.CoEducation));
        await CreateAsync(adminOne, $"/api/Hostel/buildings/{buildingOne}/rooms", Room("H-1", beds: 3));

        // The other school sees none of it, cannot add a room to the first school's building, and gets 404 for its id.
        (await ReadJsonAsync(adminTwo, "/api/Hostel/buildings")).GetArrayLength().ShouldBe(0);
        (await ReadJsonAsync(adminTwo, "/api/Hostel/rooms")).GetArrayLength().ShouldBe(0);
        (await adminTwo.PostAsync("/api/Hostel/buildings", Building("Hill House", campusOne, SchoolGenderPolicy.CoEducation))).StatusCode.ShouldNotBe(HttpStatusCode.OK);
        (await adminTwo.PostAsync($"/api/Hostel/buildings/{buildingOne}/rooms", Room("H-2", beds: 1))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadJsonAsync(adminTwo, $"/api/Hostel/buildings?campusId={campusTwo}")).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefuseAPersonOnAnotherCampusThanTheyHoldRightsOn()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Hostel]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var main = await MainCampusAsync(admin);
        var north = await AddCampusAsync(school.Id, "North", "0002");
        await CreateAsync(admin, "/api/Hostel/buildings", Building("Main House", main, SchoolGenderPolicy.CoEducation));
        await CreateAsync(admin, "/api/Hostel/buildings", Building("North House", north, SchoolGenderPolicy.CoEducation));

        await AddWardenAsync(school.Id, main);
        using var warden = await SignInAsync(SchoolDomain, PersonEmail);

        // Their own campus works; North is refused for writes and reads, and the unfiltered list shows only the main campus.
        await CreateAsync(warden, "/api/Hostel/buildings", Building("Warden House", main, SchoolGenderPolicy.CoEducation));
        (await warden.PostAsync("/api/Hostel/buildings", Building("Sneaky", north, SchoolGenderPolicy.CoEducation))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await warden.GetAsync($"/api/Hostel/buildings?campusId={north}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var listed = await ReadJsonAsync(warden, "/api/Hostel/buildings");
        listed.EnumerateArray().Select(b => b.GetProperty("name").GetString()).OrderBy(n => n).ShouldBe(["Main House", "Warden House"]);
    }

    [Test]
    public async Task ShouldRefuseEveryHostelRequestWhenTheModuleIsNotOnForTheSchool()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        (await admin.GetAsync("/api/Hostel/buildings")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PostAsync("/api/Hostel/buildings", Building("Off House", campus, SchoolGenderPolicy.CoEducation))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.GetAsync("/api/Hostel/rooms")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PostAsync($"/api/Hostel/buildings/{Guid.NewGuid()}/rooms", Room("X-1", beds: 1))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    internal static object Building(string name, Guid campus, SchoolGenderPolicy policy) => new
    {
        campusId = campus,
        name,
        genderPolicy = policy.ToString(),
    };

    internal static object Room(string number, int beds) => new
    {
        roomNumber = number,
        bedCapacity = beds,
    };

    internal static async Task<Guid> CreateAsync(HttpSession session, string path, object body)
    {
        using var response = await session.PostAsync(path, body);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    internal static async Task<Guid> MainCampusAsync(HttpSession admin) =>
        (await ReadJsonAsync(admin, "/api/Campuses")).EnumerateArray()
            .Single(c => c.GetProperty("kind").GetString() == nameof(CampusKind.Main))
            .GetProperty("id").GetGuid();

    internal static async Task<Guid> AddCampusAsync(int schoolId, string name, string code)
    {
        var campus = Campus.Create(schoolId, name, code);
        await TestApp.AddAsync(campus);
        return campus.PublicId;
    }

    /// <summary>
    /// A person with a sign-in account, a Hostel role (View and Create) on the main campus, and that campus assigned (AGENTS.md
    /// section 2: a person acts only on the campuses they are assigned to and the role gives rights on).
    /// </summary>
    internal static async Task AddWardenAsync(int schoolId, Guid mainCampus)
    {
        TestApp.UseTenant(schoolId);
        var person = UserDetails.Create(schoolId, "Warden", null, "Khan", UserType.Teacher, null);
        await TestApp.AddAsync(person);

        var userId = await TestApp.RunAsUserAsync(schoolId, PersonEmail, TestApp.AdministratorPassword, []);
        await PersonAccountFixtures.LinkAccountAsync(PersonEmail, person.Id);
        await GiveHostelRightsAsync(schoolId, userId, mainCampus);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campus = await context.Campuses.SingleAsync(c => c.PublicId == mainCampus);
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));
        await context.SaveChangesAsync();
    }

    /// <summary>A school role with View and Create on Hostel, limited to one campus (ADR-022).</summary>
    internal static async Task GiveHostelRightsAsync(int schoolId, string userId, Guid campusPublicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, "Warden");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Hostel);
        var campus = await context.Campuses.SingleAsync(c => c.PublicId == campusPublicId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, false, true, true, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        await context.SaveChangesAsync();
    }

    internal static async Task<JsonElement> ReadJsonAsync(HttpSession session, string path)
    {
        using var response = await session.GetAsync(path);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, path);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    internal static async Task<HttpSession> SignInToSchoolAsync(int schoolId, string domain, string email)
    {
        await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        return await SignInAsync(domain, email);
    }

    internal static async Task<HttpSession> SignInAsync(string domain, string email)
    {
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }
}
