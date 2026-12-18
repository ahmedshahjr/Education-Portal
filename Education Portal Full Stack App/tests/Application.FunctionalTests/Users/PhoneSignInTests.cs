using System.Net;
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
/// Sign-in by email or by an international phone number (EDP-51). A phone is matched only within the school whose domain the
/// request came to, only when it is in +country form, and only when exactly one person of that school has it. Every refusal
/// is the same generic 401 as a wrong password.
/// </summary>
public class PhoneSignInTests : TestBase
{
    private const string Phone = "+92 300 1234567";

    [Test]
    public async Task ShouldSignInWithTheInternationalPhoneAsWellAsTheEmail()
    {
        await SetUpPersonAsync("Phone One", "phone-one.localhost", "ali@phone-one.localhost", Phone);
        var session = TestHttp.CreateDevelopmentSession("phone-one.localhost");

        using var byPhone = await session.SignInAsync("+923001234567", TestApp.AdministratorPassword);
        byPhone.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var byEmail = await session.SignInAsync("ali@phone-one.localhost", TestApp.AdministratorPassword);
        byEmail.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task ShouldRefuseANationalNumberWithoutItsCountryCode()
    {
        await SetUpPersonAsync("Phone Two", "phone-two.localhost", "ali@phone-two.localhost", Phone);
        var session = TestHttp.CreateDevelopmentSession("phone-two.localhost");

        // The format is refused before any password is checked (the same as a malformed email).
        using var response = await session.SignInAsync("0300 1234567", TestApp.AdministratorPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldRefuseAPhoneThatTwoPeopleOfTheSchoolShare()
    {
        var school = await SetUpPersonAsync("Phone Three", "phone-three.localhost", "ali@phone-three.localhost", Phone);
        await AddPersonAsync(school.Id, "Sara", Phone);
        var session = TestHttp.CreateDevelopmentSession("phone-three.localhost");

        using var response = await session.SignInAsync("+923001234567", TestApp.AdministratorPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldNotSignInWithAnotherSchoolsPhone()
    {
        await SetUpPersonAsync("Phone Four", "phone-four.localhost", "ali@phone-four.localhost", Phone);
        await SetUpPersonAsync("Phone Five", "phone-five.localhost", "zain@phone-five.localhost", "+92 333 7654321");
        var session = TestHttp.CreateDevelopmentSession("phone-five.localhost");

        // The number belongs to a person of phone-four; on phone-five it names no account.
        using var response = await session.SignInAsync(Phone, TestApp.AdministratorPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldRefuseAWrongPasswordWithThePhone()
    {
        await SetUpPersonAsync("Phone Six", "phone-six.localhost", "ali@phone-six.localhost", Phone);
        var session = TestHttp.CreateDevelopmentSession("phone-six.localhost");

        using var response = await session.SignInAsync("+923001234567", "Wrong-password-value-1");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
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
