using System.Net;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using static EducationPortal.Application.FunctionalTests.Users.PersonAccountFixtures;

namespace EducationPortal.Application.FunctionalTests.Users;

/// <summary>
/// A school without a domain signs in and resets passwords on the master tenant's domain (ADR-020), by email or by phone
/// (EDP-51). The phone is looked up across those schools only, and a number that two of their people share matches nobody.
/// </summary>
public class HostedSchoolPhoneTests : TestBase
{
    private const string Phone = "+92 300 1234567";
    private const string CompactPhone = "+923001234567";

    [Test]
    public async Task ShouldSignInByPhoneOnTheMasterDomainAndActAsTheSchool()
    {
        await SetUpPersonAsync("Hosted One", null, "ali@hosted-one.local", Phone);
        var session = TestHttp.CreateDevelopmentSession(); // the master tenant's domain

        using var response = await session.SignInAsync(Phone, TestApp.AdministratorPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var schools = await session.GetAsync("/api/Schools");
        schools.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task ShouldRefuseAPhoneThatPeopleOfTwoHostedSchoolsShare()
    {
        await SetUpPersonAsync("Hosted Two", null, "ali@hosted-two.local", Phone);
        var other = await TestApp.AddSchoolAsync("Hosted Three", null);
        await AddPersonAsync(other.Id, "Sara", Phone);
        var session = TestHttp.CreateDevelopmentSession();

        using var response = await session.SignInAsync(CompactPhone, TestApp.AdministratorPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldNotFindAPhoneOfASchoolWithItsOwnDomainOnTheMasterDomain()
    {
        await SetUpPersonAsync("Own Domain", "own-phone.localhost", "ali@own-phone.localhost", Phone);
        var session = TestHttp.CreateDevelopmentSession();

        using var response = await session.SignInAsync(CompactPhone, TestApp.AdministratorPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldNotSignInByPhoneToAHostedSchoolThatIsSwitchedOff()
    {
        var school = await SetUpPersonAsync("Hosted Off", null, "ali@hosted-off.local", Phone);
        await DeactivateAsync(school.Id);
        var session = TestHttp.CreateDevelopmentSession();

        using var response = await session.SignInAsync(CompactPhone, TestApp.AdministratorPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldNotSignInToAHostedSchoolByPhoneOnAnotherSchoolsDomain()
    {
        await SetUpPersonAsync("Hosted Four", null, "ali@hosted-four.local", Phone);
        await TestApp.AddSchoolAsync("Domain School", "domain-school.localhost");
        var session = TestHttp.CreateDevelopmentSession("domain-school.localhost");

        using var response = await session.SignInAsync(CompactPhone, TestApp.AdministratorPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldFindTheAccountOfAHostedSchoolForAPasswordResetOnTheMasterDomain()
    {
        await SetUpPersonAsync("Hosted Reset", null, "ali@hosted-reset.local", Phone);
        var masterId = TestApp.MasterSchoolId;

        using var scope = ScopeOfMaster();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        var byEmail = await identity.FindPasswordResetAccountAsync(masterId, true, "ali@hosted-reset.local");
        var byPhone = await identity.FindPasswordResetAccountAsync(masterId, true, Phone);

        byEmail.ShouldNotBeNull().Email.ShouldBe("ali@hosted-reset.local");
        byPhone.ShouldNotBeNull().UserId.ShouldBe(byEmail.UserId);
    }

    [Test]
    public async Task ShouldNotFindAnotherDomainsAccountForAPasswordResetOnTheMasterDomain()
    {
        await SetUpPersonAsync("Own Reset", "own-reset.localhost", "ali@own-reset.localhost", Phone);

        using var scope = ScopeOfMaster();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        (await identity.FindPasswordResetAccountAsync(TestApp.MasterSchoolId, true, "ali@own-reset.localhost")).ShouldBeNull();
        (await identity.FindPasswordResetAccountAsync(TestApp.MasterSchoolId, true, Phone)).ShouldBeNull();
    }

    private static IServiceScope ScopeOfMaster()
    {
        var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        return scope;
    }

    private static async Task DeactivateAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var school = await context.Schools.SingleAsync(s => s.Id == schoolId);
        school.Deactivate();
        await context.SaveChangesAsync();
    }
}
