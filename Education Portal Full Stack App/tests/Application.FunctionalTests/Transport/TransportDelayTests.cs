using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Transport;

/// <summary>
/// Route delays (EDP-71, delay alerts). A reported delay is recorded on its route, and each guardian with academic notices of a student
/// seated on the route gets one notice, once. A school without the Transport module is refused.
/// </summary>
public class TransportDelayTests : TestBase
{
    private const string SchoolDomain = "school1.localhost";
    private const string AdminEmail = "admin@school1.local";

    [Test]
    public async Task ShouldRecordTheDelayAndNoticeTheGuardianOfASeatedStudent()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await MainCampusAsync(admin);
        var vehicle = await CreateAsync(admin, "/api/Transport/vehicles", new
        {
            campusId = campus,
            plateNumber = "DLY-100",
            seatCapacity = 3,
            fitnessExpiry = "2027-06-30",
            insuranceExpiry = "2027-03-31",
        });
        var route = await CreateAsync(admin, "/api/Transport/routes", new { campusId = campus, name = "North loop" });
        var stop = await CreateAsync(admin, $"/api/Transport/routes/{route}/stops", new { name = "Johar Town", pickupTime = "07:00:00", sequence = 1 });
        (await admin.PutAsync($"/api/Transport/routes/{route}/vehicle", new { vehicleId = vehicle })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var student = await CreateStudentOnCampusAsync(admin, campus, "Ali", "Khan");
        (await admin.PostAsync($"/api/Transport/routes/{route}/allocations", new { stopId = stop, studentId = student })).StatusCode.ShouldBe(HttpStatusCode.OK);
        var guardianAccount = await LinkGuardianAsync(school.Id, student);
        TestApp.RunAsExistingUser(school.Id, await AdministratorIdAsync(), [Roles.Administrator]);

        var delay = await CreateAsync(admin, $"/api/Transport/routes/{route}/delays", new { delayMinutes = 25, reason = "Road works" });

        delay.ShouldNotBe(Guid.Empty);
        var notices = await OutboxNoticesAsync(school.Id, guardianAccount);
        notices.Count.ShouldBe(1);
        // The notice is about the route's campus, so the delivery log can filter it by campus (EDP-48).
        notices.Single().CampusId.ShouldBe(await TestApp.MainCampusIdAsync(school.Id));
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id));
        (await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().RouteDelays.SingleAsync()).DelayMinutes.ShouldBe(25);
    }

    [Test]
    public async Task ShouldRefuseADelayWhenTheSchoolHasNoTransportModule()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);

        var response = await admin.PostAsync($"/api/Transport/routes/{Guid.NewGuid()}/delays", new { delayMinutes = 10 });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    /// <summary>Links one guardian with academic notices to the student and returns the guardian's account id.</summary>
    private static async Task<string> LinkGuardianAsync(int schoolId, Guid student)
    {
        var guardian = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Hina", LastName = "Khan", UserType = UserType.Parent, Phone = "+15555550902" });
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = guardian, StudentId = student });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = guardian,
            StudentId = student,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = true,
            ReceivesFinancialNotices = false,
        });
        return await StudentPortalFixtures.CreateStudentAccountAsync(schoolId, SchoolDomain, "hina", guardian);
    }

    private static async Task<string> AdministratorIdAsync()
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return (await userManager.FindByNameAsync(AdminEmail))!.Id;
    }

    private static async Task<List<OutboxMessage>> OutboxNoticesAsync(int schoolId, string account)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.OutboxMessages
            .Where(m => m.RecipientAccountId == account && m.Channel == OutboxChannel.InApp && m.SourceKey.StartsWith("route-delay:"))
            .ToListAsync();
    }

    private static async Task<Guid> CreateAsync(HttpSession admin, string path, object body)
    {
        using var response = await admin.PostAsync(path, body);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private static async Task<Guid> CreateStudentOnCampusAsync(HttpSession admin, Guid campus, string firstName, string lastName)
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
        var student = await response.Content.ReadFromJsonAsync<Guid>();
        (await admin.PutAsync($"/api/UserDetails/{student}/campuses", new { campusIds = new[] { campus } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return student;
    }

    private static async Task<Guid> MainCampusAsync(HttpSession admin)
    {
        using var response = await admin.GetAsync("/api/Campuses");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var campuses = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        return campuses.EnumerateArray()
            .Single(c => c.GetProperty("kind").GetString() == nameof(CampusKind.Main))
            .GetProperty("id").GetGuid();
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
