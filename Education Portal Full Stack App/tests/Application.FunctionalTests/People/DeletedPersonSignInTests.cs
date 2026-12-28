using System.Net;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Users.Commands.DeleteUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.FunctionalTests.People;

/// <summary>Removing a person closes their sign-in at once (SEC-AUTHN-08, EDP-64).</summary>
public class DeletedPersonSignInTests : TestBase
{
    [Test]
    public async Task ShouldEndTheSessionAndRefuseSignInOfARemovedPerson()
    {
        const string domain = "removed-person.localhost";
        var school = await TestApp.AddSchoolAsync("Removed Person", domain);
        TestApp.UseTenant(school.Id);
        var person = UserDetails.Create(school.Id, "Omar", null, "Student", UserType.Student, null);
        await TestApp.AddAsync(person);
        await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "omar", person.PublicId);
        var admin = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);

        using var session = TestHttp.CreateDevelopmentSession(domain);
        using var signedIn = await session.SignInAsync($"omar@{domain}", TestApp.AdministratorPassword);
        signedIn.StatusCode.ShouldBe(HttpStatusCode.OK);

        TestApp.RunAsExistingUser(school.Id, admin, [Roles.Administrator]);
        await TestApp.SendAsync(new DeleteUserDetailsCommand { Id = person.PublicId });

        using var afterRemoval = await session.GetCurrentUserAsync();
        afterRemoval.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var second = TestHttp.CreateDevelopmentSession(domain);
        using var refused = await second.SignInAsync($"omar@{domain}", TestApp.AdministratorPassword);
        refused.StatusCode.ShouldNotBe(HttpStatusCode.OK);
    }
}
