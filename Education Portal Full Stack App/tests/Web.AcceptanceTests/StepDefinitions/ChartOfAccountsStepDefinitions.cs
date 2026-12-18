namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class ChartOfAccountsStepDefinitions(ChartOfAccountsPage chartOfAccountsPage)
{
    [BeforeScenario("ChartOfAccounts")]
    public static async Task BeforeChartOfAccountsScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario. The sign-in and school registration steps are shared with the other features.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(new RegisterSchoolPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
        container.RegisterInstanceAs(new ChartOfAccountsPage(page));
    }

    [AfterScenario("ChartOfAccounts")]
    public static async Task AfterChartOfAccountsScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [When("the school administrator opens the chart of accounts page")]
    public Task WhenTheSchoolAdministratorOpensTheChartOfAccounts()
        => chartOfAccountsPage.GotoAsync();

    [When("the school administrator adds the standard chart of accounts")]
    public Task WhenTheSchoolAdministratorAddsTheStandardChart()
        => chartOfAccountsPage.AddStandardChartAsync();

    [When("the school administrator adds the top-level account {string} named {string} of type {string}")]
    public Task WhenTheSchoolAdministratorAddsAnAccount(string code, string name, string type)
        => chartOfAccountsPage.AddTopLevelAccountAsync(code, name, type);

    [Then("the chart of accounts lists the account {string} named {string}")]
    public Task ThenTheChartOfAccountsListsTheAccount(string code, string name)
        => chartOfAccountsPage.AssertAccountListedAsync(code, name);
}
