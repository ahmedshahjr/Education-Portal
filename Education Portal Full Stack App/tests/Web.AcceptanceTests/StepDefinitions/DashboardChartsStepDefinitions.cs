using EducationPortal.Web.AcceptanceTests.Seeding;

namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

/// <summary>The dashboard charts of a school and of the master portal, drawn from real data (EDP-85).</summary>
[Binding]
public sealed class DashboardChartsStepDefinitions(IObjectContainer container)
{
    private SchoolSeeder.SeededSchool? _school;

    [BeforeScenario("DashboardCharts")]
    public static async Task BeforeDashboardChartsScenario(IObjectContainer container)
    {
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(page);
    }

    [AfterScenario("DashboardCharts")]
    public static async Task AfterDashboardChartsScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    private IPage Page => container.Resolve<IPage>();

    [Given("a school with a campus for the dashboard charts")]
    public async Task GivenASchoolWithACampus()
    {
        _school = await SchoolSeeder.CreateSchoolWithTeacherAsync();
    }

    [Given("the visitor has chosen Arabic")]
    public Task GivenTheVisitorHasChosenArabic()
        => container.Resolve<IBrowserContext>().AddCookiesAsync(
        [
            new() { Name = "__Host-Culture", Value = "c%3Dar%7Cuic%3Dar", Domain = _school!.Domain, Path = "/", Secure = true },
        ]);

    [Then("the page is laid out right to left")]
    public Task ThenThePageIsRightToLeft()
        => Assertions.Expect(Page.Locator("html")).ToHaveAttributeAsync("dir", "rtl");

    [When("the chart administrator signs in on the school's domain")]
    public Task WhenTheChartAdministratorSignsIn()
        => SignInAsync(_school!.Domain, _school.AdministratorEmail, _school.AdministratorPassword);

    [When("the master administrator signs in to see the charts")]
    public async Task WhenTheMasterAdministratorSignsIn()
    {
        await SignInAsync("localhost", SchoolSeeder.MasterAdministratorEmail, SchoolSeeder.MasterAdministratorPassword);

        // The master lands on the schools screen, so the dashboard is opened from there.
        await Page.GotoAsync(FrontendUrl("localhost", "/"));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [Then("the chart {string} is visible")]
    public async Task ThenTheChartIsVisible(string title)
    {
        // The charts load when scrolled into view, so the placeholder is brought on screen first.
        await Page.Keyboard.PressAsync("End");
        await Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Name = title, Exact = true })).ToBeVisibleAsync();
    }

    private async Task SignInAsync(string host, string email, string password)
    {
        await Page.GotoAsync(FrontendUrl(host, "/login"));
        var inputs = Page.Locator("input");
        await inputs.Nth(0).FillAsync(email);
        await inputs.Nth(1).FillAsync(password);
        await Page.Locator("button[type=submit]").ClickAsync();
        await Page.WaitForURLAsync(url => !new Uri(url).AbsolutePath.StartsWith("/login", StringComparison.Ordinal));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    private static string FrontendUrl(string host, string path)
    {
        var frontend = new UriBuilder(AspireSetup.App.GetEndpoint(Services.WebFrontend)) { Host = host };
        return new Uri(frontend.Uri, path).ToString();
    }
}
