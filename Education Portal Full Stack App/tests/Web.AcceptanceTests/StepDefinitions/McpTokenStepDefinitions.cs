namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class McpTokenStepDefinitions(ApiTokensPage apiTokensPage)
{
    [Given("the portal owner has switched AI tool access on for the portal")]
    public async Task GivenThePortalOwnerHasSwitchedAccessOn()
    {
        // The portal owner is someone else, so signs in with a browser context of their own.
        await using var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        var loginPage = new LoginPage(page);
        await loginPage.GotoAsync();
        await loginPage.SignInAsDevelopmentAdministrator();
        await new McpAccessPage(page).SwitchPortalOnAsync();
    }

    [When("the school administrator opens the access token screen")]
    public Task WhenTheSchoolAdministratorOpensTheAccessTokenScreen() => apiTokensPage.GotoAsync();

    [When("the school administrator switches AI tool access for the school {word}")]
    public Task WhenTheSchoolAdministratorSwitchesAccess(string state) => apiTokensPage.SetAccessAsync(state == "on");

    [When("the school administrator creates an access token named {string}")]
    public Task WhenTheSchoolAdministratorCreatesAnAccessToken(string name) => apiTokensPage.CreateTokenAsync(name, StudentAdmissionStepDefinitions.AdministratorPassword);

    [Then("the new token is shown once")]
    public Task ThenTheNewTokenIsShownOnce() => apiTokensPage.AssertTokenShownOnceAsync();

    [Then("the token {string} is listed as {string}")]
    public Task ThenTheTokenIsListedAs(string name, string state) => apiTokensPage.AssertStateAsync(name, state);

    [When("the school administrator revokes the token {string}")]
    public Task WhenTheSchoolAdministratorRevokesTheToken(string name) => apiTokensPage.RevokeAsync(name);

    [Then("the screen says AI tool access is off")]
    public Task ThenTheScreenSaysAccessIsOff() => apiTokensPage.AssertOffNoticeAsync();
}
