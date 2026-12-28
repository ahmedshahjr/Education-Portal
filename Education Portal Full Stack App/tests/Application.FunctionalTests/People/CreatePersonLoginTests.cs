using EducationPortal.Application.Common.Exceptions;
using System.Net;
using EducationPortal.Application.Users.Commands.CreatePersonLogin;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.FunctionalTests.People;

/// <summary>An existing person, such as an admitted student, can be given one login (EDP-64).</summary>
public class CreatePersonLoginTests : TestBase
{
    [Test]
    public async Task ShouldGiveAPersonOneLoginThatCanSignIn()
    {
        const string domain = "person-login.localhost";
        var school = await TestApp.AddSchoolAsync("Person Login", domain);
        TestApp.UseTenant(school.Id);
        var person = UserDetails.Create(school.Id, "Omar", null, "Student", UserType.Student, null);
        await TestApp.AddAsync(person);
        var admin = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, admin, [Roles.Administrator]);
        var command = new CreatePersonLoginCommand { PersonId = person.PublicId, Email = $"omar@{domain}", OneTimePassword = TestApp.AdministratorPassword };

        await TestApp.SendAsync(command);

        using var session = TestHttp.CreateDevelopmentSession(domain);
        using var signedIn = await session.SignInAsync(command.Email, command.OneTimePassword);
        signedIn.StatusCode.ShouldBe(HttpStatusCode.OK);

        TestApp.RunAsExistingUser(school.Id, admin, [Roles.Administrator]);
        var again = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(command with { Email = $"omar2@{domain}" }));
        again.Errors.ShouldContainKey("PersonId");
    }

    [Test]
    public async Task ShouldRefuseAPersonOfAnotherSchoolAndANonAdministrator()
    {
        var school = await TestApp.AddSchoolAsync("Login Own", "login-own.localhost");
        var other = await TestApp.AddSchoolAsync("Login Other", "login-other.localhost");
        TestApp.UseTenant(other.Id);
        var stranger = UserDetails.Create(other.Id, "Zed", null, "Student", UserType.Student, null);
        await TestApp.AddAsync(stranger);
        var admin = await TestApp.RunAsUserAsync(school.Id, "admin@login-own.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var command = new CreatePersonLoginCommand { PersonId = stranger.PublicId, Email = "zed@login-own.localhost", OneTimePassword = TestApp.AdministratorPassword };

        TestApp.RunAsExistingUser(school.Id, admin, [Roles.Administrator]);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(command));

        TestApp.RunAsExistingUser(school.Id, admin, []);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(command));
    }
}
