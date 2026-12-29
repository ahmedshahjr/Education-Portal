namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class ClubsStepDefinitions(ClubsPage clubsPage)
{
    [BeforeScenario("Clubs")]
    public static async Task BeforeClubsScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario. The shared "registered by its administrator" step needs the register
        // and login pages, so they are registered here too.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(page);
        container.RegisterInstanceAs(new RegisterSchoolPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
        container.RegisterInstanceAs(new ClubsPage(page));
    }

    [AfterScenario("Clubs")]
    public static async Task AfterClubsScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [When("the school administrator opens the clubs page")]
    public Task WhenTheSchoolAdministratorOpensTheClubsPage()
        => clubsPage.GotoAsync();

    [When("the school administrator adds the club {string} with the description {string}")]
    public Task WhenTheSchoolAdministratorAddsTheClub(string name, string description)
        => clubsPage.AddClub(name, description);

    [When("the school administrator tries to add a club with the name {string}")]
    public Task WhenTheSchoolAdministratorTriesToAddAClub(string name)
        => clubsPage.TryToAddClub(name);

    [Then("the clubs list shows the club {string} on the main campus with {int} members")]
    public Task ThenTheClubsListShowsTheClub(string name, int members)
        => clubsPage.AssertClubListed(name, "Main campus", members);

    [Then("the clubs form does not send the club")]
    public Task ThenTheClubsFormDoesNotSendTheClub()
        => clubsPage.AssertNoClubSent();

    [When("the school administrator opens the club {string}")]
    public Task WhenTheSchoolAdministratorOpensTheClub(string name)
        => clubsPage.OpenClub(name);

    [Then("the page of the club {string} survives a reload and leads back to the list")]
    public Task ThenTheClubPageSurvivesAReload(string name)
        => clubsPage.AssertClubPageSurvivesReload(name);
}
