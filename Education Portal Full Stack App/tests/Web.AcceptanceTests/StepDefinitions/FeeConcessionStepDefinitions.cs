using EducationPortal.Web.AcceptanceTests.Seeding;

namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class FeeConcessionStepDefinitions
{
    private SchoolSeeder.SeededSchool? _school;
    private SchoolSeeder.ConcessionApprover? _principal;
    private readonly List<IBrowserContext> _contexts = [];
    private FeeConcessionsPage? _page;

    [AfterScenario("FeeConcessions")]
    public async Task CloseBrowsers()
    {
        foreach (var context in _contexts)
        {
            await context.DisposeAsync();
        }
    }

    [Given("a school with a pending concession proposed by its administrator")]
    public async Task GivenASchoolWithAPendingConcession()
    {
        _school = await SchoolSeeder.CreateSchoolWithTeacherAsync();
        _principal = await SchoolSeeder.SeedPendingConcessionAsync(_school);
    }

    [When("the school administrator approves the concession with a reason")]
    public async Task WhenTheAdministratorApproves()
    {
        _page = await SignInAndOpenAsync(_school!.AdministratorEmail, _school.AdministratorPassword);
        await _page.Act("Approve", "My own proposal");
    }

    [When("the principal approves the concession with a reason")]
    public async Task WhenThePrincipalApproves()
    {
        _page = await SignInAndOpenAsync(_principal!.Email, _principal.Password);
        await _page.Act("Approve", "Merit list checked");
    }

    [When("the principal revokes the concession with a reason")]
    public Task WhenThePrincipalRevokes() => _page!.Act("Revoke", "Scholarship ended");

    [Then("the concessions screen refuses the approval")]
    public Task ThenTheApprovalIsRefused() => _page!.AssertMessage("You do not have permission to do this.");

    [Then("the concessions screen says the concession is approved")]
    public Task ThenTheConcessionIsApproved() => _page!.AssertMessage("The concession is approved.");

    [Then("the concessions screen says the concession is revoked")]
    public Task ThenTheConcessionIsRevoked() => _page!.AssertMessage("The concession is revoked from today.");

    /// <summary>A fresh browser context per account, so each has its own session.</summary>
    private async Task<FeeConcessionsPage> SignInAndOpenAsync(string email, string password)
    {
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        _contexts.Add(context);
        var page = await context.NewPageAsync();

        // A school with its own domain signs in on that domain only, so the screens are opened on it.
        var school = new UriBuilder(AspireSetup.App.GetEndpoint(Services.WebFrontend)) { Host = _school!.Domain }.Uri;
        var login = new LoginPage(page);
        await page.GotoAsync(new Uri(school, "login").ToString());
        await login.SetEmail(email);
        await login.SetPassword(password);
        await login.ClickLogin();
        await login.AssertAccountMenuVisible();

        var concessions = new FeeConcessionsPage(page);
        await page.GotoAsync(new Uri(school, "fees/concessions").ToString());
        await concessions.ChooseCampus(_principal!.CampusName);
        return concessions;
    }
}
