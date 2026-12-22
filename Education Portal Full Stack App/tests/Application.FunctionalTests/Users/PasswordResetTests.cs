using System.Net;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Users;

/// <summary>
/// Password reset by emailed link (EDP-51). The link is only for an account of the school whose domain the request came
/// to; the answer to a request never shows whether an account exists; a token works once and only for its account, and
/// changing the password ends every session.
/// </summary>
public class PasswordResetTests : TestBase
{
    private const string Phone = "+92 300 1234567";
    private const string NewPassword = "Fresh-password-value-2";

    [Test]
    public async Task ShouldAnswerTheSameForAnUnknownIdentifierAsForAKnownOne()
    {
        await SetUpPersonAsync("Reset One", "reset-one.localhost", "ali@reset-one.localhost", Phone);
        var session = TestHttp.CreateDevelopmentSession("reset-one.localhost");

        using var known = await session.PostAsync(RequestPath, new { identifier = "ali@reset-one.localhost" });
        using var unknown = await session.PostAsync(RequestPath, new { identifier = "nobody@reset-one.localhost" });

        known.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        unknown.StatusCode.ShouldBe(HttpStatusCode.Accepted);
    }

    [Test]
    public async Task ShouldFindTheAccountByAPhoneWrittenWithSpacesAndDashes()
    {
        var school = await SetUpPersonAsync("Reset Two", "reset-two.localhost", "ali@reset-two.localhost", Phone);

        // The stored number is +923001234567; the typed one is normalised before the lookup (ContactRules.NormalizeE164).
        using var scope = ScopeOf(school.Id);
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        var account = await identity.FindPasswordResetAccountAsync(school.Id, "+92-300 123 4567");

        account.ShouldNotBeNull();
        account.Email.ShouldBe("ali@reset-two.localhost");
    }

    [Test]
    public async Task ShouldRefuseANationalNumberWithoutItsCountryCode()
    {
        await SetUpPersonAsync("Reset Three", "reset-three.localhost", "ali@reset-three.localhost", Phone);
        var session = TestHttp.CreateDevelopmentSession("reset-three.localhost");

        using var response = await session.PostAsync(RequestPath, new { identifier = "0300 1234567" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsAccount()
    {
        var owner = await SetUpPersonAsync("Reset Four", "reset-four.localhost", "ali@reset-four.localhost", Phone);
        var other = await SetUpPersonAsync("Reset Five", "reset-five.localhost", "zain@reset-five.localhost", "+92 333 7654321");

        using var scope = ScopeOf(other.Id);
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        (await identity.FindPasswordResetAccountAsync(other.Id, "ali@reset-four.localhost")).ShouldBeNull();
        (await identity.FindPasswordResetAccountAsync(other.Id, Phone)).ShouldBeNull();
        (await identity.FindPasswordResetAccountAsync(owner.Id, "ali@reset-four.localhost")).ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldSetTheNewPasswordWithAValidLinkAndEndTheOldOne()
    {
        var school = await SetUpPersonAsync("Reset Six", "reset-six.localhost", "ali@reset-six.localhost", Phone);
        var (userId, token) = await IssueTokenAsync(school.Id, "ali@reset-six.localhost");
        var session = TestHttp.CreateDevelopmentSession("reset-six.localhost");

        using var reset = await session.PostAsync(CompletePath, new { userId, token, newPassword = NewPassword });

        reset.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var oldPassword = await session.SignInAsync("ali@reset-six.localhost", TestApp.AdministratorPassword);
        oldPassword.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var newPassword = await session.SignInAsync("ali@reset-six.localhost", NewPassword);
        newPassword.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task ShouldRefuseTheSameLinkASecondTime()
    {
        var school = await SetUpPersonAsync("Reset Seven", "reset-seven.localhost", "ali@reset-seven.localhost", Phone);
        var (userId, token) = await IssueTokenAsync(school.Id, "ali@reset-seven.localhost");
        var session = TestHttp.CreateDevelopmentSession("reset-seven.localhost");
        using var first = await session.PostAsync(CompletePath, new { userId, token, newPassword = NewPassword });
        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var second = await session.PostAsync(CompletePath, new { userId, token, newPassword = "Another-password-value-3" });

        second.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldRefuseALinkWithAForgedToken()
    {
        var school = await SetUpPersonAsync("Reset Eight", "reset-eight.localhost", "ali@reset-eight.localhost", Phone);
        var (userId, _) = await IssueTokenAsync(school.Id, "ali@reset-eight.localhost");
        var session = TestHttp.CreateDevelopmentSession("reset-eight.localhost");

        using var response = await session.PostAsync(CompletePath, new { userId, token = "forged-token", newPassword = NewPassword });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldRefuseAPasswordThatBreaksThePolicy()
    {
        var school = await SetUpPersonAsync("Reset Nine", "reset-nine.localhost", "ali@reset-nine.localhost", Phone);
        var (userId, token) = await IssueTokenAsync(school.Id, "ali@reset-nine.localhost");
        var session = TestHttp.CreateDevelopmentSession("reset-nine.localhost");

        // Fourteen characters is one short of the 15-character minimum (SEC-AUTHN-03).
        using var response = await session.PostAsync(CompletePath, new { userId, token, newPassword = "Short-pass-14" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private const string RequestPath = "/api/Users/password-reset";
    private const string CompletePath = "/api/Users/password-reset/complete";

    /// <summary>A scope on the school's tenant, so the school's own queries (its people) are filtered to it, as on a request.</summary>
    private static IServiceScope ScopeOf(int schoolId)
    {
        var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        return scope;
    }

    private static async Task<(string UserId, string Token)> IssueTokenAsync(int schoolId, string email)
    {
        using var scope = ScopeOf(schoolId);
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var account = await identity.FindPasswordResetAccountAsync(schoolId, email);
        account.ShouldNotBeNull();

        var token = await identity.GeneratePasswordResetTokenAsync(account.UserId);
        return (account.UserId, token);
    }

    /// <summary>A school with one person who has a phone and a sign-in account linked to that person.</summary>
    private static async Task<EntityIds> SetUpPersonAsync(string name, string domain, string email, string phone)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var personId = await AddPersonAsync(school.Id, "Ali", phone);
        await LinkAccountAsync(email, personId);
        return school;
    }

    private static async Task<int> AddPersonAsync(int schoolId, string firstName, string phone)
    {
        TestApp.UseTenant(schoolId);
        var person = UserDetails.Create(schoolId, firstName, null, "Khan", UserType.Teacher, phone);
        await TestApp.AddAsync(person);
        return person.Id;
    }

    private static async Task LinkAccountAsync(string email, int personId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        user.ShouldNotBeNull();
        user.UserDetailsId = personId;
        (await userManager.UpdateAsync(user)).Succeeded.ShouldBeTrue();
    }
}
