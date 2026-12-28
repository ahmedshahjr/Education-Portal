using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.FunctionalTests.Transport;

/// <summary>
/// The fleet and routes of a campus (Transport module, EDP-71 step 1). A plate and a route name are unique per campus, another school
/// never reads or changes them, and every request is refused while the Transport module is off for the school.
/// </summary>
public class TransportTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string OtherSchoolDomain = "school2.localhost";
    private const string AdminEmail = "admin@school1.local";
    private const string OtherAdminEmail = "admin@school2.local";

    [Test]
    public async Task ShouldAddAndListVehiclesAndRoutesOnACampus()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        await CreateAsync(admin, "/api/Transport/vehicles", Vehicle("lhr-1234", campus, seats: 40));
        (await admin.PostAsync("/api/Transport/vehicles", Vehicle("LHR-1234", campus, seats: 40))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var vehicles = await ReadJsonAsync(admin, $"/api/Transport/vehicles?campusId={campus}");
        var vehicle = vehicles.EnumerateArray().Single();
        vehicle.GetProperty("plateNumber").GetString().ShouldBe("LHR-1234");
        vehicle.GetProperty("seatCapacity").GetInt32().ShouldBe(40);

        await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "North loop" });
        (await admin.PostAsync("/api/Transport/routes", new { campusId = campus, name = "North loop" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadJsonAsync(admin, "/api/Transport/routes")).EnumerateArray().Single().GetProperty("name").GetString().ShouldBe("North loop");
    }

    [Test]
    public async Task ShouldRefuseVehiclesWithZeroSeats()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        (await admin.PostAsync("/api/Transport/vehicles", Vehicle("KHI-0001", campus, seats: 0))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldNeverLetAnotherSchoolReadOrChangeTransport()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Transport]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Transport]);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var campusOne = await MainCampusAsync(adminOne);
        var campusTwo = await MainCampusAsync(adminTwo);

        await CreateAsync(adminOne, "/api/Transport/vehicles", Vehicle("ISB-7001", campusOne, seats: 30));

        // The other school sees none of it and cannot add a vehicle to the first school's campus.
        (await ReadJsonAsync(adminTwo, "/api/Transport/vehicles")).GetArrayLength().ShouldBe(0);
        (await adminTwo.PostAsync("/api/Transport/vehicles", Vehicle("ISB-7002", campusOne, seats: 30))).StatusCode.ShouldNotBe(HttpStatusCode.OK);
        (await ReadJsonAsync(adminTwo, $"/api/Transport/vehicles?campusId={campusTwo}")).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefuseEveryTransportRequestWhenTheModuleIsNotOnForTheSchool()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        (await admin.GetAsync("/api/Transport/vehicles")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PostAsync("/api/Transport/vehicles", Vehicle("ABC-1", campus, seats: 10))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PostAsync("/api/Transport/routes", new { campusId = campus, name = "East" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task ShouldReadARouteWithItsStopsInPickupOrderAndHideItFromAnotherSchool()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Transport]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Transport]);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var campus = await MainCampusAsync(adminOne);

        var route = await CreateAsync(adminOne, "/api/Transport/routes", new { campusId = campus, name = "Model Town loop" });
        await CreateAsync(adminOne, $"/api/Transport/routes/{route}/stops", new { name = "South gate", pickupTime = "07:40:00", sequence = 2 });
        await CreateAsync(adminOne, $"/api/Transport/routes/{route}/stops", new { name = "North gate", pickupTime = "07:10:00", sequence = 1 });

        var detail = await ReadJsonAsync(adminOne, $"/api/Transport/routes/{route}");
        detail.GetProperty("id").GetGuid().ShouldBe(route);
        detail.GetProperty("campusId").GetGuid().ShouldBe(campus);
        detail.GetProperty("name").GetString().ShouldBe("Model Town loop");
        var stops = detail.GetProperty("stops").EnumerateArray().ToList();
        stops.Select(stop => stop.GetProperty("name").GetString()).ShouldBe(["North gate", "South gate"]);
        stops[0].GetProperty("pickupTime").GetString().ShouldBe("07:10:00");
        stops[0].GetProperty("sequence").GetInt32().ShouldBe(1);

        // Another school's row is a 404, never a 403 that would confirm the route exists.
        (await adminTwo.GetAsync($"/api/Transport/routes/{route}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await adminOne.GetAsync($"/api/Transport/routes/{Guid.NewGuid()}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldRenameARouteWithinItsCampusAndKeepNamesUnique()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Transport]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Transport]);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var campus = await MainCampusAsync(adminOne);

        var north = await CreateAsync(adminOne, "/api/Transport/routes", new { campusId = campus, name = "North loop" });
        await CreateAsync(adminOne, "/api/Transport/routes", new { campusId = campus, name = "South loop" });

        (await adminOne.PutAsync($"/api/Transport/routes/{north}", new { name = "  Airport loop  " })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var renamed = await ReadJsonAsync(adminOne, $"/api/Transport/routes/{north}");
        renamed.GetProperty("name").GetString().ShouldBe("Airport loop");

        // A name another route on the campus already has is refused; keeping the route's own name is allowed.
        (await adminOne.PutAsync($"/api/Transport/routes/{north}", new { name = "South loop" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await adminOne.PutAsync($"/api/Transport/routes/{north}", new { name = "Airport loop" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Another school cannot rename it, and it is a 404 there, not a 403.
        (await adminTwo.PutAsync($"/api/Transport/routes/{north}", new { name = "Stolen" })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadJsonAsync(adminOne, $"/api/Transport/routes/{north}")).GetProperty("name").GetString().ShouldBe("Airport loop");
    }

    [Test]
    public async Task ShouldDeleteAnUnassignedVehicleAndRefuseOneAssignedToARoute()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Transport]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Transport]);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var campus = await MainCampusAsync(adminOne);

        var spare = await CreateAsync(adminOne, "/api/Transport/vehicles", Vehicle("SPR-0001", campus, seats: 20));
        var assigned = await CreateAsync(adminOne, "/api/Transport/vehicles", Vehicle("ASG-0002", campus, seats: 30));
        var route = await CreateAsync(adminOne, "/api/Transport/routes", new { campusId = campus, name = "East loop" });
        (await adminOne.PutAsync($"/api/Transport/routes/{route}/vehicle", new { vehicleId = assigned })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadJsonAsync(adminOne, $"/api/Transport/routes/{route}")).GetProperty("vehicleId").GetGuid().ShouldBe(assigned);

        // Another school cannot delete it.
        (await adminTwo.DeleteAsync($"/api/Transport/vehicles/{spare}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // A vehicle assigned to a route is refused and stays.
        (await adminOne.DeleteAsync($"/api/Transport/vehicles/{assigned}")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadJsonAsync(adminOne, $"/api/Transport/vehicles?campusId={campus}")).EnumerateArray().Count().ShouldBe(2);

        // An unassigned vehicle is deleted.
        (await adminOne.DeleteAsync($"/api/Transport/vehicles/{spare}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadJsonAsync(adminOne, $"/api/Transport/vehicles?campusId={campus}")).EnumerateArray().Select(v => v.GetProperty("plateNumber").GetString()).ShouldBe(["ASG-0002"]);
    }

    [Test]
    public async Task ShouldSetAMonthlyFeeOnAStopAndRefuseAnInvalidOne()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var route = await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "Fee loop" });

        await CreateAsync(admin, $"/api/Transport/routes/{route}/stops", new { name = "Mall", pickupTime = "07:20:00", sequence = 1, monthlyFee = 1500.50 });
        (await admin.PostAsync($"/api/Transport/routes/{route}/stops", new { name = "Free", pickupTime = "07:30:00", sequence = 2, monthlyFee = -1 })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.PostAsync($"/api/Transport/routes/{route}/stops", new { name = "Dear", pickupTime = "07:40:00", sequence = 3, monthlyFee = 100001 })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var stops = (await ReadJsonAsync(admin, $"/api/Transport/routes/{route}")).GetProperty("stops").EnumerateArray().ToList();
        stops.Count.ShouldBe(1);
        stops[0].GetProperty("monthlyFee").GetDecimal().ShouldBe(1500.50m);
    }

    private static object Vehicle(string plate, Guid campus, int seats) => new
    {
        campusId = campus,
        plateNumber = plate,
        seatCapacity = seats,
        fitnessExpiry = "2027-06-30",
        insuranceExpiry = "2027-03-31",
    };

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
