using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.FunctionalTests.Transport;

/// <summary>
/// Route stops, the vehicle of a route and student seats (EDP-71 step 2). A route's seats are capped by its vehicle, a student holds one
/// open seat at a time, a student must be on the route's campus, and a route without a vehicle takes no students.
/// </summary>
public class TransportAllocationTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string AdminEmail = "admin@school1.local";
    private const string OtherSchoolDomain = "school2.localhost";
    private const string OtherAdminEmail = "admin@school2.local";

    [Test]
    public async Task ShouldCapAStopsRouteAtTheVehicleSeatsAndOneSeatPerStudent()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "RTE-100",
            seatCapacity = 1,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });
        var route = await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "West loop" });
        var stop = await CreateAsync(admin, $"/api/Transport/routes/{route}/stops", new { name = "Gulberg gate", pickupTime = "07:10:00", sequence = 1 });

        // No vehicle yet: the route takes no students.
        var first = await CreateStudentOnCampusAsync(admin, campus, "Ali", "Khan");
        (await admin.PostAsync($"/api/Transport/routes/{route}/allocations", new { stopId = stop, studentId = first })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        (await admin.PutAsync($"/api/Transport/routes/{route}/vehicle", new { vehicleId = vehicle })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await CreateAllocationAsync(admin, route, stop, first)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // One seat only, and the student already holds one.
        var second = await CreateStudentOnCampusAsync(admin, campus, "Sara", "Malik");
        (await CreateAllocationAsync(admin, route, stop, second)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await CreateAllocationAsync(admin, route, stop, first)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldCapASharedVehicleAcrossEveryRouteThatRunsIt()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        // One bus with one seat runs two routes: the seat is shared, not one per route.
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "RTE-300",
            seatCapacity = 1,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });
        var northRoute = await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "North loop" });
        var southRoute = await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "South loop" });
        var northStop = await CreateAsync(admin, $"/api/Transport/routes/{northRoute}/stops", new { name = "North gate", pickupTime = "07:30:00", sequence = 1 });
        var southStop = await CreateAsync(admin, $"/api/Transport/routes/{southRoute}/stops", new { name = "South gate", pickupTime = "07:40:00", sequence = 1 });
        (await admin.PutAsync($"/api/Transport/routes/{northRoute}/vehicle", new { vehicleId = vehicle })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.PutAsync($"/api/Transport/routes/{southRoute}/vehicle", new { vehicleId = vehicle })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var first = await CreateStudentOnCampusAsync(admin, campus, "Omar", "Rafiq");
        (await CreateAllocationAsync(admin, northRoute, northStop, first)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var second = await CreateStudentOnCampusAsync(admin, campus, "Zara", "Ahmed");
        (await CreateAllocationAsync(admin, southRoute, southStop, second)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldRefuseAStudentWhoIsNotOnTheRoutesCampus()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "RTE-200",
            seatCapacity = 5,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });
        var route = await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "East loop" });
        var stop = await CreateAsync(admin, $"/api/Transport/routes/{route}/stops", new { name = "Model Town", pickupTime = "07:20:00", sequence = 1 });
        (await admin.PutAsync($"/api/Transport/routes/{route}/vehicle", new { vehicleId = vehicle })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // The student is admitted but is not assigned to the campus through the directory's campus list.
        var student = await CreateStudentAsync(admin, "Hira", "Shah");
        (await admin.PutAsync($"/api/UserDetails/{student}/campuses", new { campusIds = Array.Empty<Guid>() })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await CreateAllocationAsync(admin, route, stop, student)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldListTheOpenSeatsOfARouteInStopOrderAndHideThemFromAnotherSchool()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var campus = await MainCampusAsync(adminOne);

        var vehicle = await CreateAsync(adminOne, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "ROS-100",
            seatCapacity = 3,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });
        var route = await CreateAsync(adminOne, "/api/Transport/routes", new { campusId = campus, name = "Roster loop" });
        var lateStop = await CreateAsync(adminOne, $"/api/Transport/routes/{route}/stops", new { name = "Late gate", pickupTime = "07:40:00", sequence = 2 });
        var earlyStop = await CreateAsync(adminOne, $"/api/Transport/routes/{route}/stops", new { name = "Early gate", pickupTime = "07:10:00", sequence = 1 });
        (await adminOne.PutAsync($"/api/Transport/routes/{route}/vehicle", new { vehicleId = vehicle })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var late = await CreateStudentOnCampusAsync(adminOne, campus, "Zain", "Latif");
        var early = await CreateStudentOnCampusAsync(adminOne, campus, "Amna", "Nadeem");
        (await CreateAllocationAsync(adminOne, route, lateStop, late)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CreateAllocationAsync(adminOne, route, earlyStop, early)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var seats = (await ReadJsonAsync(adminOne, $"/api/Transport/routes/{route}/allocations")).EnumerateArray().ToList();
        seats.Select(s => s.GetProperty("stopName").GetString()).ShouldBe(["Early gate", "Late gate"]);
        seats[0].GetProperty("studentName").GetString().ShouldBe("Amna Nadeem");

        (await adminTwo.GetAsync($"/api/Transport/routes/{route}/allocations")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldDownloadARoutesRosterAsAPdfAndHideItFromAnotherSchool()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var campus = await MainCampusAsync(adminOne);

        var vehicle = await CreateAsync(adminOne, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "PDF-100",
            seatCapacity = 2,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });
        var route = await CreateAsync(adminOne, "/api/Transport/routes", new { campusId = campus, name = "Roster pdf loop" });
        var stop = await CreateAsync(adminOne, $"/api/Transport/routes/{route}/stops", new { name = "Gate", pickupTime = "07:10:00", sequence = 1 });
        (await adminOne.PutAsync($"/api/Transport/routes/{route}/vehicle", new { vehicleId = vehicle })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var student = await CreateStudentOnCampusAsync(adminOne, campus, "Hina", "Qureshi");
        (await CreateAllocationAsync(adminOne, route, stop, student)).StatusCode.ShouldBe(HttpStatusCode.OK);

        using var response = await adminOne.GetAsync($"/api/Transport/routes/{route}/roster.pdf");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/pdf");
        var bytes = await response.Content.ReadAsByteArrayAsync();
        System.Text.Encoding.ASCII.GetString(bytes, 0, 5).ShouldBe("%PDF-");

        using var other = await adminTwo.GetAsync($"/api/Transport/routes/{route}/roster.pdf");
        other.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldRecordTheHistoryOfARouteInTheChangeAudit()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "HIS-100",
            seatCapacity = 2,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });
        var route = await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "History loop" });
        (await admin.PutAsync($"/api/Transport/routes/{route}/vehicle", new { vehicleId = vehicle })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // The route's creation and its vehicle assignment, newest first, and nothing from any other record.
        var entries = await ReadJsonAsync(admin, $"/api/ChangeAudit?entityType=TransportRoute&entityId={route}");
        var actions = entries.EnumerateArray().Select(e => e.GetProperty("action").GetString()).ToList();
        actions.ShouldBe(["Modified", "Added"]);
    }

    [Test]
    public async Task ShouldLogBoardingsOnAnOpenSeatAndListThemForTheDayOnlyToTheirOwnSchool()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        using var adminOne = await SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var campus = await MainCampusAsync(adminOne);

        var vehicle = await CreateAsync(adminOne, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "BRD-100",
            seatCapacity = 2,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });
        var route = await CreateAsync(adminOne, "/api/Transport/routes", new { campusId = campus, name = "Boarding loop" });
        var stop = await CreateAsync(adminOne, $"/api/Transport/routes/{route}/stops", new { name = "Gate", pickupTime = "07:10:00", sequence = 1 });
        (await adminOne.PutAsync($"/api/Transport/routes/{route}/vehicle", new { vehicleId = vehicle })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var student = await CreateStudentOnCampusAsync(adminOne, campus, "Zain", "Ahmed");
        var seat = await CreateAsync(adminOne, $"/api/Transport/routes/{route}/allocations", new { stopId = stop, studentId = student });

        (await adminOne.PostAsync($"/api/Transport/routes/{route}/boardings", new { allocationId = seat, kind = "Boarded" })).StatusCode.ShouldBe(HttpStatusCode.OK);

        var today = await ReadJsonAsync(adminOne, $"/api/Transport/routes/{route}/boardings");
        var entries = today.EnumerateArray().ToList();
        entries.Count.ShouldBe(1);
        entries[0].GetProperty("kind").GetString().ShouldBe("Boarded");
        entries[0].GetProperty("studentName").GetString().ShouldBe("Zain Ahmed");

        // The same movement twice on one day is refused and not logged again; the drop-off is a different movement and is logged.
        (await adminOne.PostAsync($"/api/Transport/routes/{route}/boardings", new { allocationId = seat, kind = "Boarded" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await adminOne.PostAsync($"/api/Transport/routes/{route}/boardings", new { allocationId = seat, kind = "Dropped" })).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(adminOne, $"/api/Transport/routes/{route}/boardings")).GetArrayLength().ShouldBe(2);

        // Another school sees nothing: the route is not found there.
        using var other = await adminTwo.GetAsync($"/api/Transport/routes/{route}/boardings");
        other.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldListStudentSeatsFilteredByRouteVehicleAndState()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);

        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "LST-100",
            seatCapacity = 4,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });
        var route = await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "Listing loop" });
        var otherRoute = await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "Empty loop" });
        var stop = await CreateAsync(admin, $"/api/Transport/routes/{route}/stops", new { name = "Gate", pickupTime = "07:10:00", sequence = 1, monthlyFee = 150 });
        (await admin.PutAsync($"/api/Transport/routes/{route}/vehicle", new { vehicleId = vehicle })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var active = await CreateStudentOnCampusAsync(admin, campus, "Hira", "Malik");
        var ended = await CreateStudentOnCampusAsync(admin, campus, "Omar", "Qureshi");
        await CreateAsync(admin, $"/api/Transport/routes/{route}/allocations", new { stopId = stop, studentId = active });
        var endedSeat = await CreateAsync(admin, $"/api/Transport/routes/{route}/allocations", new { stopId = stop, studentId = ended });
        (await admin.DeleteAsync($"/api/Transport/routes/{route}/allocations/{endedSeat}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        static int CountOf(JsonElement list) => list.GetArrayLength();
        var all = await ReadJsonAsync(admin, $"/api/Transport/allocations?campusId={campus}");
        CountOf(all).ShouldBe(2);

        var activeOnly = await ReadJsonAsync(admin, $"/api/Transport/allocations?campusId={campus}&state=Active");
        CountOf(activeOnly).ShouldBe(1);
        activeOnly[0].GetProperty("isActive").GetBoolean().ShouldBeTrue();
        activeOnly[0].GetProperty("studentName").GetString().ShouldBe("Hira Malik");
        activeOnly[0].GetProperty("monthlyFee").GetDecimal().ShouldBe(150m);

        var endedOnly = await ReadJsonAsync(admin, $"/api/Transport/allocations?campusId={campus}&state=Ended");
        CountOf(endedOnly).ShouldBe(1);
        endedOnly[0].GetProperty("isActive").GetBoolean().ShouldBeFalse();

        CountOf(await ReadJsonAsync(admin, $"/api/Transport/allocations?campusId={campus}&routeId={route}")).ShouldBe(2);
        CountOf(await ReadJsonAsync(admin, $"/api/Transport/allocations?campusId={campus}&routeId={otherRoute}")).ShouldBe(0);
        CountOf(await ReadJsonAsync(admin, $"/api/Transport/allocations?campusId={campus}&vehicleId={vehicle}")).ShouldBe(2);
    }

    private static Task<HttpResponseMessage> CreateAllocationAsync(HttpSession admin, Guid route, Guid stop, Guid student) =>
        admin.PostAsync($"/api/Transport/routes/{route}/allocations", new { stopId = stop, studentId = student });

    private static async Task<Guid> CreateAsync(HttpSession admin, string path, object body)
    {
        using var response = await admin.PostAsync(path, body);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private static async Task<Guid> CreateStudentOnCampusAsync(HttpSession admin, Guid campus, string firstName, string lastName)
    {
        var student = await CreateStudentAsync(admin, firstName, lastName);
        (await admin.PutAsync($"/api/UserDetails/{student}/campuses", new { campusIds = new[] { campus } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return student;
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
