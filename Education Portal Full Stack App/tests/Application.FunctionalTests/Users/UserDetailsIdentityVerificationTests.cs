using System.Net;
using System.Net.Http.Json;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Identity;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Users.Commands.VerifyIdentityNumber;
using EducationPortal.Application.Users.Queries.GetMyRights;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Users;

/// <summary>
/// A person's identity number can be verified (EDP-27). Verifying needs the Staff Edit right for a person, or the Students Edit
/// right for a student. A verified number is read-only: only an administrator or the Principal may change it, with a reason,
/// and the override is audited with the reason and the masked values only. Every refusal is tested with another school, a
/// switched-off module, a missing right and no sign-in.
/// </summary>
public class UserDetailsIdentityVerificationTests : TestBase
{
    private const string SchoolDomain = "identity-verify.localhost";
    private const string AdminEmail = "admin@identity-verify.local";
    private const string FirstNumber = "35202-1234567-1";
    private const string SecondNumber = "35202-7654321-9";
    private const string PrincipalEmail = "principal@identity-verify.local";
    private const string StaffEditorOverrideEmail = "staff-editor-override@identity-verify.local";

    [Test]
    public async Task ShouldVerifyAPersonsNumberAndRecordWhoAndWhen()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreatePersonWithNumberAsync(setup, FirstNumber);

        using var response = await setup.Admin.PostAsync($"/api/UserDetails/{personId}/identity-number/verify");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await ReadPersonAsync(setup.SchoolId, personId);
        stored.VerifiedAt.ShouldNotBeNull();
        stored.VerifiedBy.ShouldBe(setup.AdminUserId);
    }

    [Test]
    public async Task ShouldAuditTheVerificationWithoutTheNumber()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreatePersonWithNumberAsync(setup, FirstNumber);

        using var response = await setup.Admin.PostAsync($"/api/UserDetails/{personId}/identity-number/verify");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var events = await ReadAuditAsync(SecurityAuditEventType.IdentityNumberVerified, setup.AdminUserId);
        events.Count.ShouldBe(1);
        events[0].ActorUserId.ShouldBe(setup.AdminUserId);
        events[0].Details.ShouldBeNull();
        var audited = (events[0].TargetId ?? string.Empty) + (events[0].ActorUserId ?? string.Empty);
        audited.ShouldNotContain(FirstNumber);
    }

    [Test]
    public async Task ShouldRefuseToVerifyAPersonWithoutANumber()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreatePersonWithNumberAsync(setup, number: null);

        using var response = await setup.Admin.PostAsync($"/api/UserDetails/{personId}/identity-number/verify");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsPersonWhenVerifying()
    {
        var setup = await SetUpSchoolAsync();
        var other = await TestApp.AddSchoolAsync("Other Identity", "other-identity.localhost");
        var otherPersonId = await AddPersonAsync(other.Id, number: FirstNumber);

        using var response = await setup.Admin.PostAsync($"/api/UserDetails/{otherPersonId}/identity-number/verify");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadPersonAsync(other.Id, otherPersonId)).VerifiedAt.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseVerifyingWhileTheStaffModuleIsSwitchedOff()
    {
        // The master switches the module off before the school exists, so no entitlement of the school is cached yet.
        await SetModuleActiveAsync(ModuleCode.Staff, active: false);
        try
        {
            var setup = await SetUpSchoolAsync();
            var personId = await CreatePersonWithNumberAsync(setup, FirstNumber);

            using var response = await setup.Admin.PostAsync($"/api/UserDetails/{personId}/identity-number/verify");

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await response.Content.ReadAsStringAsync()).ShouldContain("MODULE_NOT_ENABLED");
            (await ReadPersonAsync(setup.SchoolId, personId)).VerifiedAt.ShouldBeNull();
        }
        finally
        {
            // The master's switch is shared by every test, so it is switched back on.
            await SetModuleActiveAsync(ModuleCode.Staff, active: true);
        }
    }

    [Test]
    public async Task ShouldRefuseVerifyingWithoutASignIn()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreatePersonWithNumberAsync(setup, FirstNumber);
        using var anonymous = TestHttp.CreateDevelopmentSession(SchoolDomain);

        using var response = await anonymous.PostAsync($"/api/UserDetails/{personId}/identity-number/verify");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ReadPersonAsync(setup.SchoolId, personId)).VerifiedAt.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseVerifyingAPersonWithoutTheStaffEditRight()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreatePersonWithNumberAsync(setup, FirstNumber);
        using var viewer = await SignInWithRightAsync(setup.SchoolId, "viewer", ModuleCode.Staff, canEdit: false);

        using var response = await viewer.PostAsync($"/api/UserDetails/{personId}/identity-number/verify");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadPersonAsync(setup.SchoolId, personId)).VerifiedAt.ShouldBeNull();
    }

    [Test]
    public async Task ShouldLetAStaffEditorVerifyAPerson()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreatePersonWithNumberAsync(setup, FirstNumber);
        using var editor = await SignInWithRightAsync(setup.SchoolId, "staff-editor", ModuleCode.Staff, canEdit: true);

        using var response = await editor.PostAsync($"/api/UserDetails/{personId}/identity-number/verify");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadPersonAsync(setup.SchoolId, personId)).VerifiedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRefuseAStaffEditorVerifyingAStudentWithoutTheStudentsRight()
    {
        var setup = await SetUpSchoolAsync();
        var studentId = await CreateStudentWithNumberAsync(setup, FirstNumber);
        using var editor = await SignInWithRightAsync(setup.SchoolId, "staff-only", ModuleCode.Staff, canEdit: true);

        using var response = await editor.PostAsync($"/api/UserDetails/{studentId}/identity-number/verify");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task ShouldLetAStudentsEditorVerifyAStudentAndStampTheStudentProfile()
    {
        var setup = await SetUpSchoolAsync();
        var studentId = await CreateStudentWithNumberAsync(setup, FirstNumber);
        using var editor = await SignInWithRightAsync(setup.SchoolId, "students-editor", ModuleCode.Students, canEdit: true);

        using var response = await editor.PostAsync($"/api/UserDetails/{studentId}/identity-number/verify");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadPersonAsync(setup.SchoolId, studentId)).VerifiedAt.ShouldNotBeNull();
        (await ReadProfileAsync(setup.SchoolId, studentId)).VerifiedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRefuseChangingAVerifiedNumberWithoutAReason()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreateVerifiedPersonAsync(setup, FirstNumber);

        using var response = await setup.Admin.PutAsync($"/api/UserDetails/{personId}", Person(SecondNumber, reason: null));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadPersonAsync(setup.SchoolId, personId)).VerifiedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldLetAnAdministratorChangeAVerifiedNumberWithAReasonAndAuditIt()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreateVerifiedPersonAsync(setup, FirstNumber);

        using var response = await setup.Admin.PutAsync($"/api/UserDetails/{personId}", Person(SecondNumber, reason: "Typing error on the form"));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await ReadPersonAsync(setup.SchoolId, personId);
        stored.VerifiedAt.ShouldBeNull();
        stored.Masked.ShouldBe(IdentityNumberMask.Mask(SecondNumber));

        var events = await ReadAuditAsync(SecurityAuditEventType.IdentityNumberOverridden, setup.AdminUserId);
        events.Count.ShouldBe(1);
        var details = events[0].Details ?? string.Empty;
        details.ShouldContain("Typing error on the form");
        details.ShouldContain(IdentityNumberMask.Mask(FirstNumber));
        details.ShouldContain(IdentityNumberMask.Mask(SecondNumber));
        details.ShouldNotContain(FirstNumber);
        details.ShouldNotContain(SecondNumber);
    }

    [Test]
    public async Task ShouldRefuseAStaffEditorChangingAVerifiedNumberEvenWithAReason()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreateVerifiedPersonAsync(setup, FirstNumber);
        using var editor = await SignInWithRightAsync(setup.SchoolId, "staff-editor-override", ModuleCode.Staff, canEdit: true);

        using var response = await editor.PutAsync($"/api/UserDetails/{personId}", Person(SecondNumber, reason: "Please"));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).ShouldContain("IDENTITY_NUMBER_VERIFIED");
        (await ReadPersonAsync(setup.SchoolId, personId)).VerifiedAt.ShouldNotBeNull();
        (await ReadAuditAsync(SecurityAuditEventType.IdentityNumberOverridden, await FindUserIdAsync(StaffEditorOverrideEmail))).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldLetThePrincipalChangeAVerifiedNumberWithAReason()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreateVerifiedPersonAsync(setup, FirstNumber);
        using var principal = await SignInAsPrincipalAsync(setup.SchoolId);

        using var response = await principal.PutAsync($"/api/UserDetails/{personId}", Person(SecondNumber, reason: "Corrected from the passport"));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadAuditAsync(SecurityAuditEventType.IdentityNumberOverridden, await FindUserIdAsync(PrincipalEmail))).Count.ShouldBe(1);
    }

    [Test]
    public async Task ShouldRefuseThePrincipalChangingAVerifiedNumberWithoutAReason()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreateVerifiedPersonAsync(setup, FirstNumber);
        using var principal = await SignInAsPrincipalAsync(setup.SchoolId);

        using var response = await principal.PutAsync($"/api/UserDetails/{personId}", Person(SecondNumber, reason: "  "));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadPersonAsync(setup.SchoolId, personId)).VerifiedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRefuseThePrincipalEditingAPersonWhoseNumberIsNotVerified()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreatePersonWithNumberAsync(setup, FirstNumber);
        using var principal = await SignInAsPrincipalAsync(setup.SchoolId);

        using var response = await principal.PutAsync($"/api/UserDetails/{personId}", Person(SecondNumber, reason: "Corrected"));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadPersonAsync(setup.SchoolId, personId)).Masked.ShouldBe(IdentityNumberMask.Mask(FirstNumber));
    }

    [Test]
    public async Task ShouldKeepTheVerificationWhenAnUpdateDoesNotTouchTheNumber()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreateVerifiedPersonAsync(setup, FirstNumber);

        using var response = await setup.Admin.PutAsync($"/api/UserDetails/{personId}", Person(number: null, reason: null, lastName: "Changed"));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadPersonAsync(setup.SchoolId, personId)).VerifiedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRemoveTheVerificationWhenTheAdministratorClearsTheDocumentWithAReason()
    {
        var setup = await SetUpSchoolAsync();
        var personId = await CreateVerifiedPersonAsync(setup, FirstNumber);

        using var response = await setup.Admin.PutAsync(
            $"/api/UserDetails/{personId}",
            new { firstName = "Sara", lastName = "Khan", userType = nameof(UserType.Teacher), clearIdentityDocument = true, identityOverrideReason = "Document withdrawn" });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await ReadPersonAsync(setup.SchoolId, personId);
        stored.Masked.ShouldBeNull();
        stored.VerifiedAt.ShouldBeNull();
    }

    private sealed record SchoolSetup(int SchoolId, string AdminUserId, HttpSession Admin);

    private sealed record StoredPerson(DateTimeOffset? VerifiedAt, string? VerifiedBy, string? Masked);

    private async Task<SchoolSetup> SetUpSchoolAsync()
    {
        await TestApp.RunAsAdministratorAsync();
        using var master = await CommercialHttp.SignInAsMasterAsync();
        var country = await TestApp.AddCountryAsync("PK", "Pakistan", ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync("Identity Verify", SchoolDomain);
        using var assign = await master.PutAsync($"/api/Schools/{school.PublicId}/country", new { countryId = country.PublicId });
        assign.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var adminUserId = await TestApp.RunAsUserAsync(school.Id, AdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(SchoolDomain);
        using var signIn = await session.SignInAsync(AdminEmail, TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        return new SchoolSetup(school.Id, adminUserId, session);
    }

    private async Task<Guid> CreatePersonWithNumberAsync(SchoolSetup setup, string? number)
    {
        var id = await AddPersonAsync(setup.SchoolId, number);
        return id;
    }

    private async Task<Guid> CreateVerifiedPersonAsync(SchoolSetup setup, string number)
    {
        var id = await AddPersonAsync(setup.SchoolId, number);
        using var verify = await setup.Admin.PostAsync($"/api/UserDetails/{id}/identity-number/verify");
        verify.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return id;
    }

    /// <summary>Adds a teacher of the school, with the number (encrypted) when one is given. Written in the master scope.</summary>
    private static async Task<Guid> AddPersonAsync(int schoolId, string? number)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var person = UserDetails.Create(schoolId, "Sara", null, "Khan", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        if (number is not null)
        {
            person.RecordIdentityDocument(IdentityDocumentType.Cnic, await EncryptAsync(number), IdentityNumberMask.Mask(number));
            await context.SaveChangesAsync();
        }

        return person.PublicId;
    }

    /// <summary>Admits a student (a person with a student profile) with the number, in the master scope.</summary>
    private static async Task<Guid> CreateStudentWithNumberAsync(SchoolSetup setup, string number)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var person = UserDetails.Create(setup.SchoolId, "Ali", null, "Khan", UserType.Student, null);
        var profile = StudentProfile.Create(
            person,
            new StudentAdmissionDetails(
                new DateOnly(2015, 1, 1), Gender.Male, "Father Khan", "Pakistani", "Street 1", "Karachi", "Class 5", null, "+923001234567", today),
            today);
        context.UserDetails.Add(person);
        context.StudentProfiles.Add(profile);
        await context.SaveChangesAsync();

        var cipher = await EncryptAsync(number);
        person.RecordIdentityDocument(IdentityDocumentType.Cnic, cipher, IdentityNumberMask.Mask(number));
        profile.RecordIdentityDocument(IdentityDocumentType.Cnic, cipher, IdentityNumberMask.Mask(number));
        await context.SaveChangesAsync();
        return person.PublicId;
    }

    /// <summary>Encrypts a number as the application does. The main test scope has the secret store the encryptor needs.</summary>
    private static async Task<string> EncryptAsync(string number)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        var encryptor = scope.ServiceProvider.GetRequiredService<IFieldEncryptor>();
        return await encryptor.EncryptAsync(number, CancellationToken.None);
    }

    /// <summary>Gives a new account of the school a role with one module's View (and Edit when asked), and signs it in.</summary>
    private async Task<HttpSession> SignInWithRightAsync(int schoolId, string name, ModuleCode module, bool canEdit)
    {
        var email = $"{name}@identity-verify.local";
        var userId = await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, []);
        await GiveRoleAsync(schoolId, userId, name, module, canEdit);
        var session = TestHttp.CreateDevelopmentSession(SchoolDomain);
        using var signIn = await session.SignInAsync(email, TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }

    /// <summary>Signs in an account that holds the school's Principal role (no administrator role).</summary>
    private async Task<HttpSession> SignInAsPrincipalAsync(int schoolId)
    {
        var userId = await TestApp.RunAsUserAsync(schoolId, PrincipalEmail, TestApp.AdministratorPassword, []);
        await GivePrincipalRoleAsync(schoolId, userId);

        var session = TestHttp.CreateDevelopmentSession(SchoolDomain);
        using var signIn = await session.SignInAsync(PrincipalEmail, TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }

    private static async Task GivePrincipalRoleAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var principalRole = await context.SchoolRoles.SingleOrDefaultAsync(r => r.SchoolId == schoolId && r.Name == "Principal")
            ?? SchoolRole.Create(schoolId, "Principal");
        if (principalRole.Id == 0)
        {
            context.SchoolRoles.Add(principalRole);
            await context.SaveChangesAsync();
        }

        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, principalRole.Id));
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldTellThePrincipalAccountItHoldsThePrincipalRoleInTheRights()
    {
        var setup = await SetUpSchoolAsync();
        var principalId = await TestApp.RunAsUserAsync(setup.SchoolId, "rights-principal@identity-verify.local", TestApp.AdministratorPassword, []);
        await GivePrincipalRoleAsync(setup.SchoolId, principalId);
        TestApp.UseTenant(setup.SchoolId);

        var rights = await TestApp.SendAsync<MyRightsDto>(new GetMyRightsQuery());

        rights.IsPrincipal.ShouldBeTrue();
    }

    private static async Task GiveRoleAsync(int schoolId, string userId, string name, ModuleCode module, bool canEdit)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, $"Role {name}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var moduleEntity = await context.Modules.SingleAsync(m => m.Code == module);
        var campus = await context.Campuses.FirstAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, moduleEntity, campus, allCampuses: true, canView: true, canCreate: false, canEdit: canEdit, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        await context.SaveChangesAsync();
    }

    /// <summary>The master's switch for a module (IsActive). An inactive module is off for every school.</summary>
    private static async Task SetModuleActiveAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active)
        {
            module.Activate();
        }
        else
        {
            module.Deactivate();
        }

        await context.SaveChangesAsync();
    }

    private static async Task<string> FindUserIdAsync(string email)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email) ?? throw new InvalidOperationException("The account is missing.");
        return user.Id;
    }

    private static async Task<StoredPerson> ReadPersonAsync(int schoolId, Guid personId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var person = await context.UserDetails.AsNoTracking().SingleAsync(u => u.PublicId == personId);
        return new StoredPerson(person.IdentityVerifiedAt, person.IdentityVerifiedBy, person.IdentityNumberMasked);
    }

    private static async Task<StoredPerson> ReadProfileAsync(int schoolId, Guid personId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var profile = await context.StudentProfiles.AsNoTracking().SingleAsync(s => s.UserDetails.PublicId == personId);
        return new StoredPerson(profile.IdentityVerifiedAt, profile.IdentityVerifiedBy, profile.IdentityNumberMasked);
    }

    /// <summary>The audit records of one type written by one actor. The audit log is not reset between tests, so the actor narrows it.</summary>
    private static async Task<List<SecurityAuditEvent>> ReadAuditAsync(SecurityAuditEventType type, string actorUserId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents.AsNoTracking()
            .Where(e => e.EventType == type && e.ActorUserId == actorUserId)
            .ToListAsync();
    }

    private static object Person(string? number, string? reason, string lastName = "Khan") => new
    {
        firstName = "Sara",
        lastName,
        userType = nameof(UserType.Teacher),
        identityDocument = number is null ? null : nameof(IdentityDocumentType.Cnic),
        identityNumber = number,
        identityOverrideReason = reason,
    };
}
