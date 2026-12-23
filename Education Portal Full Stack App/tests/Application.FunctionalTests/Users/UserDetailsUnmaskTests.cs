using System.Net;
using System.Net.Http.Json;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Users;

/// <summary>
/// Revealing a person's full identity number (EDP-27) is a POST that needs the Staff module and the Unmask right. It is
/// refused for another school's person (404), a switched-off module (403 MODULE_NOT_ENABLED), a user without the right (403)
/// and an anonymous caller (401). Each reveal is audited (FieldUnmasked) with the person's public id, never the number.
/// </summary>
public class UserDetailsUnmaskTests : TestBase
{
    private const string Cnic = "35202-1234567-1";
    private const string SchoolDomain = "unmask-identity.localhost";
    private const string OtherSchoolDomain = "unmask-other.localhost";
    private const string AdminEmail = "admin@unmask-identity.local";
    private const string OtherAdminEmail = "admin@unmask-other.local";

    [Test]
    public async Task ShouldRevealAPersonsFullNumberToAnAdministratorAndAuditIt()
    {
        using var session = await SignInSchoolAsync(SchoolDomain, AdminEmail, withCountry: true);
        var personId = await CreatePersonAsync(session, Cnic);

        using var response = await session.PostAsync(UnmaskPath(personId));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<string>()).ShouldBe(Cnic);
        (await CountUnmaskAuditRowsAsync(personId)).ShouldBe(1);
    }

    [Test]
    public async Task ShouldRefuseAnotherSchoolsPersonWithNotFound()
    {
        using var ownerSession = await SignInSchoolAsync(SchoolDomain, AdminEmail, withCountry: true);
        var personId = await CreatePersonAsync(ownerSession, Cnic);
        using var otherSession = await SignInSchoolAsync(OtherSchoolDomain, OtherAdminEmail, withCountry: false);

        using var response = await otherSession.PostAsync(UnmaskPath(personId));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CountUnmaskAuditRowsAsync(personId)).ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefuseTheRevealWhenTheStaffModuleIsOff()
    {
        using var session = await SignInSchoolAsync(SchoolDomain, AdminEmail, withCountry: true);
        var personId = await CreatePersonAsync(session, Cnic);
        await SwitchStaffModuleAsync(active: false);

        using var response = await session.PostAsync(UnmaskPath(personId));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain("MODULE_NOT_ENABLED");
        (await CountUnmaskAuditRowsAsync(personId)).ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefuseAUserWithoutTheUnmaskRight()
    {
        using var ownerSession = await SignInSchoolAsync(SchoolDomain, AdminEmail, withCountry: true);
        var personId = await CreatePersonAsync(ownerSession, Cnic);
        await GiveStaffRightsAsync(SchoolDomain, "viewer@unmask-identity.local", canUnmask: false);
        using var viewer = TestHttp.CreateDevelopmentSession(SchoolDomain);
        (await viewer.SignInAsync("viewer@unmask-identity.local", TestApp.AdministratorPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);

        using var response = await viewer.PostAsync(UnmaskPath(personId));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await CountUnmaskAuditRowsAsync(personId)).ShouldBe(0);
    }

    [Test]
    public async Task ShouldRevealToAUserWithTheUnmaskRight()
    {
        using var ownerSession = await SignInSchoolAsync(SchoolDomain, AdminEmail, withCountry: true);
        var personId = await CreatePersonAsync(ownerSession, Cnic);
        await GiveStaffRightsAsync(SchoolDomain, "unmasker@unmask-identity.local", canUnmask: true);
        using var holder = TestHttp.CreateDevelopmentSession(SchoolDomain);
        (await holder.SignInAsync("unmasker@unmask-identity.local", TestApp.AdministratorPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);

        using var response = await holder.PostAsync(UnmaskPath(personId));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<string>()).ShouldBe(Cnic);
    }

    [Test]
    public async Task ShouldRefuseAnAnonymousRequestWithUnauthorized()
    {
        using var ownerSession = await SignInSchoolAsync(SchoolDomain, AdminEmail, withCountry: true);
        var personId = await CreatePersonAsync(ownerSession, Cnic);
        using var anonymous = TestHttp.CreateDevelopmentSession(SchoolDomain);

        using var response = await anonymous.PostAsync(UnmaskPath(personId));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldSayWhenAPersonHasNoNumberOnFile()
    {
        using var session = await SignInSchoolAsync(SchoolDomain, AdminEmail, withCountry: true);
        var personId = await CreatePersonAsync(session, number: null);

        using var response = await session.PostAsync(UnmaskPath(personId));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).ShouldContain("IDENTITY_NUMBER_NOT_RECORDED");
    }

    private static string UnmaskPath(Guid personId) => $"/api/UserDetails/{personId}/identity-number/unmask";

    /// <summary>Signs an administrator of a school in. The Pakistan country pack is set on the first school only (a country is set once).</summary>
    private static async Task<HttpSession> SignInSchoolAsync(string domain, string adminEmail, bool withCountry)
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync($"Unmask {domain}", domain);
        if (withCountry)
        {
            using var master = await CommercialHttp.SignInAsMasterAsync();
            var country = await TestApp.AddCountryAsync("PK", "Pakistan", ["en"], "en", "Asia/Karachi", "PKR");
            using var assign = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = country.PublicId });
            assign.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }
        await TestApp.RunAsUserAsync(school.Id, adminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var signIn = await session.SignInAsync(adminEmail, TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }

    /// <summary>Adds a teacher of the school, with a CNIC when a number is given, and returns the person's public id.</summary>
    private static async Task<Guid> CreatePersonAsync(HttpSession session, string? number)
    {
        using var response = await session.PostAsync("/api/UserDetails", new
        {
            firstName = "Sara",
            lastName = "Khan",
            userType = nameof(UserType.Teacher),
            identityDocument = number is null ? null : nameof(IdentityDocumentType.Cnic),
            identityNumber = number,
        });
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    private static async Task SwitchStaffModuleAsync(bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Staff);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
        // The entitlements are cached per host for five minutes. The HTTP host is the one that answers the request, so its
        // cache is dropped, and the change is read again at once.
        using var httpScope = FunctionalTestSetup.DevelopmentFactory.Services.CreateScope();
        httpScope.ServiceProvider.GetRequiredService<IModuleEntitlementStore>().InvalidateAll();
    }

    /// <summary>A school user with a role that gives View on the Staff module, and the Unmask right only when asked.</summary>
    private static async Task GiveStaffRightsAsync(string domain, string email, bool canUnmask)
    {
        var school = await TestApp.FindSchoolIdAsync(domain) ?? throw new InvalidOperationException("The school is missing.");
        var userId = await TestApp.RunAsUserAsync(school.Id, email, TestApp.AdministratorPassword, []);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(school.Id, canUnmask ? "Unmasker" : "Staff viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Staff);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == school.Id && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true,
            canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: false, canExport: false,
            canViewHistory: false, canUnmask: canUnmask));
        context.AccountRoles.Add(AccountRole.Create(school.Id, userId, role.Id));
        await context.SaveChangesAsync();
    }

    /// <summary>Counts the reveal audit rows of one person. The row names the public id, never the number.</summary>
    private static async Task<int> CountUnmaskAuditRowsAsync(Guid personId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents
            .CountAsync(e => e.EventType == SecurityAuditEventType.FieldUnmasked && e.TargetType == nameof(UserDetails) && e.TargetId == personId.ToString());
    }
}
