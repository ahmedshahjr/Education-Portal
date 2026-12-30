using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Transport.Commands.CreateVehicle;
using EducationPortal.Application.Transport.Commands.UpdateVehicle;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPortal.Application.FunctionalTests.Transport;

/// <summary>
/// Editing a vehicle, its driver and its conductor in one save, and adding one with its crew. The crew needs its HR clearances, the seats
/// cannot drop below the ones students hold, and a refused save changes nothing.
/// </summary>
public class UpdateVehicleTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string OtherSchoolDomain = "school2.localhost";
    private const string AdminEmail = "admin@school1.local";
    private const string OtherAdminEmail = "admin@school2.local";

    [Test]
    public async Task ShouldChangeTheVehicleItsDriverAndItsConductorInOneSave()
    {
        var school = await ArrangeSchoolAsync();
        var driver = await AddStaffAsync(school, "Omar", "Driver");
        var conductor = await AddStaffAsync(school, "Bilal", "Conductor");
        using var admin = await SignInAsync(school, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        await ClearAsync(admin, campus, driver);
        await ClearAsync(admin, campus, conductor);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", Fields("OLD-100", 20, campus));

        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", new
        {
            plateNumber = " new-200 ",
            seatCapacity = 200,
            fitnessExpiry = "2028-01-31",
            insuranceExpiry = "2028-02-29",
            driverId = driver,
            conductorId = conductor,
        }), HttpStatusCode.NoContent);

        var saved = await VehicleAsync(admin, vehicle);
        saved.GetProperty("plateNumber").GetString().ShouldBe("NEW-200");
        saved.GetProperty("seatCapacity").GetInt32().ShouldBe(200);
        saved.GetProperty("fitnessExpiry").GetString().ShouldBe("2028-01-31");
        saved.GetProperty("insuranceExpiry").GetString().ShouldBe("2028-02-29");
        saved.GetProperty("campusId").GetGuid().ShouldBe(campus);
        saved.GetProperty("driverId").GetGuid().ShouldBe(driver);
        saved.GetProperty("driverName").GetString().ShouldBe("Omar Driver");
        saved.GetProperty("conductorId").GetGuid().ShouldBe(conductor);
        saved.GetProperty("conductorName").GetString().ShouldBe("Bilal Conductor");
    }

    [Test]
    public async Task ShouldRemoveTheDriverAndConductorWhenTheyAreLeftEmpty()
    {
        var school = await ArrangeSchoolAsync();
        var person = await AddStaffAsync(school, "Omar", "Driver");
        using var admin = await SignInAsync(school, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        await ClearAsync(admin, campus, person);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", Fields("CLR-100", 20, campus, person, person));

        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", Fields("CLR-100", 20)), HttpStatusCode.NoContent);

        var saved = await VehicleAsync(admin, vehicle);
        saved.GetProperty("driverId").ValueKind.ShouldBe(JsonValueKind.Null);
        saved.GetProperty("conductorId").ValueKind.ShouldBe(JsonValueKind.Null);
        saved.GetProperty("driverStatus").GetString().ShouldBe("NoDriver");
    }

    [Test]
    public async Task ShouldAddAVehicleWithItsDriverAndConductorAndRefuseOneWithoutClearances()
    {
        var school = await ArrangeSchoolAsync();
        var cleared = await AddStaffAsync(school, "Omar", "Driver");
        var notCleared = await AddStaffAsync(school, "Usman", "Tariq");
        using var admin = await SignInAsync(school, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        await ClearAsync(admin, campus, cleared);

        await ShouldNeedClearanceAsync(admin.PostAsync("/api/Transport/vehicles", Fields("ADD-100", 20, campus, cleared, notCleared)), "ConductorId");
        (await ReadJsonAsync(admin, "/api/Transport/vehicles")).GetArrayLength().ShouldBe(0);

        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", Fields("ADD-100", 20, campus, cleared, cleared));
        var saved = await VehicleAsync(admin, vehicle);
        saved.GetProperty("driverId").GetGuid().ShouldBe(cleared);
        saved.GetProperty("conductorId").GetGuid().ShouldBe(cleared);
    }

    [Test]
    public async Task ShouldSaveNothingWhenTheNewDriverOrConductorIsNotCleared()
    {
        var school = await ArrangeSchoolAsync();
        var notCleared = await AddStaffAsync(school, "Usman", "Tariq");
        using var admin = await SignInAsync(school, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", Fields("GAT-100", 20, campus));

        await ShouldNeedClearanceAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", Fields("GAT-999", 30, driver: notCleared)), "DriverId");
        await ShouldNeedClearanceAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", Fields("GAT-999", 30, conductor: notCleared)), "ConductorId");
        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", Fields("GAT-999", 30, driver: Guid.NewGuid())), HttpStatusCode.NotFound);

        var saved = await VehicleAsync(admin, vehicle);
        saved.GetProperty("plateNumber").GetString().ShouldBe("GAT-100");
        saved.GetProperty("seatCapacity").GetInt32().ShouldBe(20);
        saved.GetProperty("driverId").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Test]
    public async Task ShouldStillCorrectThePlateWhenTheUnchangedDriversClearanceHasLapsed()
    {
        var school = await ArrangeSchoolAsync();
        var driver = await AddStaffAsync(school, "Omar", "Driver");
        using var admin = await SignInAsync(school, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var police = await ClearAsync(admin, campus, driver);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", Fields("LAP-100", 20, campus, driver));
        await ShouldAnswerAsync(admin.PutAsync($"/api/StaffClearances/{police}/status", new { status = nameof(ClearanceStatus.Failed) }), HttpStatusCode.NoContent);

        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", Fields("LAP-200", 20, driver: driver)), HttpStatusCode.NoContent);

        var saved = await VehicleAsync(admin, vehicle);
        saved.GetProperty("plateNumber").GetString().ShouldBe("LAP-200");
        saved.GetProperty("driverStatus").GetString().ShouldBe("Expired");
    }

    [Test]
    public async Task ShouldRefuseAPlateTakenOnTheCampusAndAllowTheVehiclesOwn()
    {
        var school = await ArrangeSchoolAsync();
        using var admin = await SignInAsync(school, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", Fields("PLT-100", 20, campus));
        await CreateAsync(admin, "/api/Transport/vehicles", Fields("PLT-200", 20, campus));

        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", Fields("plt-200", 20)), HttpStatusCode.BadRequest);
        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", Fields("plt-100", 21)), HttpStatusCode.NoContent);
    }

    [TestCase("", 20)]
    [TestCase("ABCDEFGHIJ-0123456789", 20)]
    [TestCase("BAD-100", 0)]
    [TestCase("BAD-100", 201)]
    public async Task ShouldRefuseInvalidVehicleFields(string plate, int seats)
    {
        var school = await ArrangeSchoolAsync();
        using var admin = await SignInAsync(school, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", Fields("BAD-001", 20, campus));

        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", Fields(plate, seats)), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldRefuseVehicleDatesThatAreLeftOut()
    {
        var school = await ArrangeSchoolAsync();
        using var admin = await SignInAsync(school, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", Fields("DAT-001", 20, campus));

        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", new { plateNumber = "DAT-001", seatCapacity = 20 }), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldNotDropTheSeatsBelowTheOnesStudentsHold()
    {
        var school = await ArrangeSchoolAsync();
        using var admin = await SignInAsync(school, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", Fields("SEA-100", 5, campus));
        var route = await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "West loop" });
        var stop = await CreateAsync(admin, $"/api/Transport/routes/{route}/stops", new { name = "Gulberg gate", pickupTime = "07:10:00", sequence = 1 });
        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/routes/{route}/vehicle", new { vehicleId = vehicle }), HttpStatusCode.NoContent);
        await SeatAsync(admin, campus, route, stop, "Ali", HttpStatusCode.OK);
        await SeatAsync(admin, campus, route, stop, "Sara", HttpStatusCode.OK);

        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", Fields("SEA-100", 1)), HttpStatusCode.BadRequest);
        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{vehicle}", Fields("SEA-100", 2)), HttpStatusCode.NoContent);

        // The new seat count is the cap from now on.
        await SeatAsync(admin, campus, route, stop, "Omar", HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldRefuseAnAnonymousRequest()
    {
        using var anonymous = TestHttp.CreateDevelopmentSession(SchoolDomain);
        await ArrangeSchoolAsync();

        await ShouldAnswerAsync(anonymous.PutAsync($"/api/Transport/vehicles/{Guid.NewGuid()}", Fields("ANO-100", 20)), HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsVehicleOrStaff()
    {
        var one = await ArrangeSchoolAsync();
        var two = await TestApp.AddSchoolAsync("School Two", OtherSchoolDomain);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Transport, ModuleCode.HrPayroll]);
        var staffOfOne = await AddStaffAsync(one, "Omar", "Driver");
        using var adminOne = await SignInAsync(one, SchoolDomain, AdminEmail);
        using var adminTwo = await SignInAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        var vehicleOfOne = await CreateAsync(adminOne, "/api/Transport/vehicles", Fields("ONE-100", 20, await MainCampusAsync(adminOne)));
        var vehicleOfTwo = await CreateAsync(adminTwo, "/api/Transport/vehicles", Fields("TWO-100", 20, await MainCampusAsync(adminTwo)));

        await ShouldAnswerAsync(adminTwo.PutAsync($"/api/Transport/vehicles/{vehicleOfOne}", Fields("TWO-999", 20)), HttpStatusCode.NotFound);
        await ShouldAnswerAsync(adminTwo.PutAsync($"/api/Transport/vehicles/{vehicleOfTwo}", Fields("TWO-100", 20, driver: staffOfOne)), HttpStatusCode.NotFound);
        (await VehicleAsync(adminOne, vehicleOfOne)).GetProperty("plateNumber").GetString().ShouldBe("ONE-100");
    }

    [Test]
    public async Task ShouldRefuseWhenTheTransportModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        using var admin = await SignInAsync(school.Id, SchoolDomain, AdminEmail);

        await ShouldAnswerAsync(admin.PutAsync($"/api/Transport/vehicles/{Guid.NewGuid()}", Fields("OFF-100", 20)), HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task ShouldRefuseAUserWithoutTheEditRight()
    {
        var (school, atMain, _) = await ArrangeTwoCampusesAsync();
        await RunAsClerkAsync(school, "viewer@school1.local", canEdit: false);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(Update(atMain)));
    }

    [Test]
    public async Task ShouldRefuseAVehicleOfACampusTheUserIsNotOn()
    {
        var (school, atMain, atNorth) = await ArrangeTwoCampusesAsync();
        await RunAsClerkAsync(school, "editor@school1.local", canEdit: true);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(Update(atNorth)));
        await TestApp.SendAsync(Update(atMain));
    }

    private static UpdateVehicleCommand Update(Guid vehicle) => new()
    {
        VehicleId = vehicle,
        PlateNumber = "EDT-900",
        SeatCapacity = 25,
        FitnessExpiry = new DateOnly(2027, 6, 30),
        InsuranceExpiry = new DateOnly(2027, 3, 31),
    };

    private static object Fields(string plate, int seats, Guid? campus = null, Guid? driver = null, Guid? conductor = null) => new
    {
        campusId = campus ?? Guid.Empty,
        plateNumber = plate,
        seatCapacity = seats,
        fitnessExpiry = "2027-06-30",
        insuranceExpiry = "2027-03-31",
        driverId = driver,
        conductorId = conductor,
    };

    private static async Task<int> ArrangeSchoolAsync()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.HrPayroll, ModuleCode.Students, ModuleCode.AcademicSetup]);
        return school.Id;
    }

    /// <summary>A vehicle on the main campus and one on a second campus.</summary>
    private static async Task<(int School, Guid AtMain, Guid AtNorth)> ArrangeTwoCampusesAsync()
    {
        var school = await ArrangeSchoolAsync();
        TestApp.UseTenant(school);
        var north = Campus.Create(school, "North", "0002");
        await TestApp.AddAsync(north);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var main = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Campuses
            .Where(c => c.SchoolId == school && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
        return (school, await AddVehicleAsync(main), await AddVehicleAsync(north.PublicId));
    }

    private static Task<Guid> AddVehicleAsync(Guid campus) => TestApp.SendAsync<Guid>(new CreateVehicleCommand
    {
        CampusId = campus,
        PlateNumber = "EDT-100",
        SeatCapacity = 20,
        FitnessExpiry = new DateOnly(2027, 6, 30),
        InsuranceExpiry = new DateOnly(2027, 3, 31),
    });

    /// <summary>Signs in a clerk of the main campus with the View right on Transport, and Edit when asked.</summary>
    private static async Task RunAsClerkAsync(int schoolId, string email, bool canEdit)
    {
        var userId = await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, []);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, email[..email.IndexOf('@')]);
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Transport);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: canEdit, canDelete: false, canApprove: false, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Fleet", null, "Clerk", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
        TestApp.UseTenant(schoolId);
    }

    private static async Task<Guid> AddStaffAsync(int schoolId, string firstName, string lastName)
    {
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = UserType.Teacher });
    }

    /// <summary>Verifies the person's driving licence and police clearance in HR; returns the police clearance.</summary>
    private static async Task<Guid> ClearAsync(HttpSession admin, Guid campus, Guid staff)
    {
        var clearance = Guid.Empty;
        foreach (var type in new[] { ClearanceType.DrivingLicence, ClearanceType.PoliceClearance })
        {
            clearance = await CreateAsync(admin, "/api/StaffClearances", new { staffId = staff, campusId = campus, type = type.ToString() });
            await ShouldAnswerAsync(admin.PutAsync($"/api/StaffClearances/{clearance}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-12-31" }), HttpStatusCode.NoContent);
        }

        return clearance;
    }

    private static async Task SeatAsync(HttpSession admin, Guid campus, Guid route, Guid stop, string firstName, HttpStatusCode expected)
    {
        using var admission = await admin.PostAsync("/api/StudentAdmissions", new
        {
            firstName,
            lastName = "Khan",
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
        admission.StatusCode.ShouldBe(HttpStatusCode.Created, await admission.Content.ReadAsStringAsync());
        var student = await admission.Content.ReadFromJsonAsync<Guid>();
        await ShouldAnswerAsync(admin.PutAsync($"/api/UserDetails/{student}/campuses", new { campusIds = new[] { campus } }), HttpStatusCode.NoContent);
        await ShouldAnswerAsync(admin.PostAsync($"/api/Transport/routes/{route}/allocations", new { stopId = stop, studentId = student }), expected);
    }

    private static async Task ShouldAnswerAsync(Task<HttpResponseMessage> request, HttpStatusCode expected)
    {
        using var response = await request;
        response.StatusCode.ShouldBe(expected, await response.Content.ReadAsStringAsync());
    }

    private static async Task ShouldNeedClearanceAsync(Task<HttpResponseMessage> request, string field)
    {
        using var response = await request;
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, body);
        var problem = JsonDocument.Parse(body).RootElement;
        problem.GetProperty("code").GetString().ShouldBe("CLEARANCE_REQUIRED");
        problem.GetProperty("field").GetString().ShouldBe(field);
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

    private static async Task<JsonElement> VehicleAsync(HttpSession admin, Guid vehicle) =>
        (await ReadJsonAsync(admin, "/api/Transport/vehicles")).EnumerateArray().Single(v => v.GetProperty("id").GetGuid() == vehicle);

    private static async Task<JsonElement> ReadJsonAsync(HttpSession session, string path)
    {
        using var response = await session.GetAsync(path);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, path);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    private static async Task<HttpSession> SignInAsync(int schoolId, string domain, string email)
    {
        await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }
}
