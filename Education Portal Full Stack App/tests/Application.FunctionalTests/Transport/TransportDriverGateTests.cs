using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.FunctionalTests.Transport;

/// <summary>
/// The driver gate (EDP-71): a vehicle's driver needs a verified, unexpired driving licence and police clearance from HR, and a driver
/// whose clearance lapses blocks the vehicle's students from being seated.
/// </summary>
public class TransportDriverGateTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string AdminEmail = "admin@school1.local";

    [Test]
    public async Task ShouldAssignADriverOnlyWithBothVerifiedClearances()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.HrPayroll]);
        var driver = await AddStaffAsync(school.Id, "Omar", "Driver");
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "DRV-001",
            seatCapacity = 10,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });

        // No clearance yet: refused.
        (await admin.PutAsync($"/api/Transport/vehicles/{vehicle}/driver", new { driverId = driver })).StatusCode.ShouldNotBe(HttpStatusCode.NoContent);

        var licence = await CreateAsync(admin, "/api/StaffClearances", new { staffId = driver, campusId = campus, type = nameof(ClearanceType.DrivingLicence) });
        (await admin.PutAsync($"/api/StaffClearances/{licence}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-12-31" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // The licence alone is not enough: the police clearance is missing.
        (await admin.PutAsync($"/api/Transport/vehicles/{vehicle}/driver", new { driverId = driver })).StatusCode.ShouldNotBe(HttpStatusCode.NoContent);

        var police = await CreateAsync(admin, "/api/StaffClearances", new { staffId = driver, campusId = campus, type = nameof(ClearanceType.PoliceClearance) });
        (await admin.PutAsync($"/api/StaffClearances/{police}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-12-31" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await admin.PutAsync($"/api/Transport/vehicles/{vehicle}/driver", new { driverId = driver })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task ShouldAssignAConductorOnlyWithBothVerifiedClearances()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.HrPayroll]);
        var conductor = await AddStaffAsync(school.Id, "Bilal", "Conductor");
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "CND-001",
            seatCapacity = 10,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });

        // No clearance yet: refused. A conductor rides with children, so the same two clearances as a driver are required.
        (await admin.PutAsync($"/api/Transport/vehicles/{vehicle}/conductor", new { conductorId = conductor })).StatusCode.ShouldNotBe(HttpStatusCode.NoContent);

        var licence = await CreateAsync(admin, "/api/StaffClearances", new { staffId = conductor, campusId = campus, type = nameof(ClearanceType.DrivingLicence) });
        (await admin.PutAsync($"/api/StaffClearances/{licence}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-12-31" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PutAsync($"/api/Transport/vehicles/{vehicle}/conductor", new { conductorId = conductor })).StatusCode.ShouldNotBe(HttpStatusCode.NoContent);

        var police = await CreateAsync(admin, "/api/StaffClearances", new { staffId = conductor, campusId = campus, type = nameof(ClearanceType.PoliceClearance) });
        (await admin.PutAsync($"/api/StaffClearances/{police}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-12-31" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PutAsync($"/api/Transport/vehicles/{vehicle}/conductor", new { conductorId = conductor })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task ShouldShowEachVehiclesConductorComplianceFromTheHrClearances()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.HrPayroll]);
        var conductor = await AddStaffAsync(school.Id, "Bilal", "Conductor");
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "CCS-001",
            seatCapacity = 10,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });

        static string ConductorStatusOf(JsonElement vehicles) => vehicles.EnumerateArray().Single().GetProperty("conductorStatus").GetString()!;
        ConductorStatusOf(await ReadJsonAsync(admin, $"/api/Transport/vehicles?campusId={campus}")).ShouldBe("NoDriver");

        var licence = await CreateAsync(admin, "/api/StaffClearances", new { staffId = conductor, campusId = campus, type = nameof(ClearanceType.DrivingLicence) });
        (await admin.PutAsync($"/api/StaffClearances/{licence}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-12-31" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var police = await CreateAsync(admin, "/api/StaffClearances", new { staffId = conductor, campusId = campus, type = nameof(ClearanceType.PoliceClearance) });
        (await admin.PutAsync($"/api/StaffClearances/{police}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-12-31" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PutAsync($"/api/Transport/vehicles/{vehicle}/conductor", new { conductorId = conductor })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        ConductorStatusOf(await ReadJsonAsync(admin, $"/api/Transport/vehicles?campusId={campus}")).ShouldBe("Cleared");
    }

    [Test]
    public async Task ShouldShowEachVehiclesDriverComplianceFromTheHrClearances()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.HrPayroll]);
        var driver = await AddStaffAsync(school.Id, "Bilal", "Driver");
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "CMP-001",
            seatCapacity = 10,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });

        static string StatusOf(JsonElement vehicles) => vehicles.EnumerateArray().Single().GetProperty("driverStatus").GetString()!;
        (await ReadJsonAsync(admin, $"/api/Transport/vehicles?campusId={campus}")).EnumerateArray().Single().GetProperty("driverStatus").GetString().ShouldBe("NoDriver");

        // Both clearances valid for a long time: cleared. One ending within 30 days: expiring soon.
        var licence = await CreateAsync(admin, "/api/StaffClearances", new { staffId = driver, campusId = campus, type = nameof(ClearanceType.DrivingLicence) });
        (await admin.PutAsync($"/api/StaffClearances/{licence}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-12-31" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var police = await CreateAsync(admin, "/api/StaffClearances", new { staffId = driver, campusId = campus, type = nameof(ClearanceType.PoliceClearance) });
        (await admin.PutAsync($"/api/StaffClearances/{police}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-12-31" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PutAsync($"/api/Transport/vehicles/{vehicle}/driver", new { driverId = driver })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        StatusOf(await ReadJsonAsync(admin, $"/api/Transport/vehicles?campusId={campus}")).ShouldBe("Cleared");

        (await admin.PutAsync($"/api/StaffClearances/{police}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-01-10" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        StatusOf(await ReadJsonAsync(admin, $"/api/Transport/vehicles?campusId={campus}")).ShouldBe("ExpiringSoon");

        // A clearance that is no longer verified: the driver is expired and must be cleared again in HR.
        (await admin.PutAsync($"/api/StaffClearances/{police}/status", new { status = nameof(ClearanceStatus.Failed) })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        StatusOf(await ReadJsonAsync(admin, $"/api/Transport/vehicles?campusId={campus}")).ShouldBe("Expired");
    }

    private static async Task<Guid> AddStaffAsync(int schoolId, string firstName, string lastName)
    {
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = UserType.Teacher });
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
