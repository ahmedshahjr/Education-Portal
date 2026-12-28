using EducationPortal.Web.AcceptanceTests.Seeding;

namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

/// <summary>
/// A teacher (a school user with the Teacher role, not an administrator) sees only the menus and pages the role allows.
/// The school and the teacher are created through the API before each scenario (see <see cref="SchoolSeeder"/>).
/// </summary>
[Binding]
public sealed class RoleAwareNavigationStepDefinitions(IObjectContainer container)
{
    private SchoolSeeder.SeededSchool? _school;

    [BeforeScenario("RoleAwareNavigation")]
    public static async Task BeforeRoleAwareNavigationScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario, so each school's session stays separate.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(page);
    }

    [AfterScenario("RoleAwareNavigation")]
    public static async Task AfterRoleAwareNavigationScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    private IPage Page => container.Resolve<IPage>();

    private string SchoolUrl(string path)
    {
        var frontend = new UriBuilder(AspireSetup.App.GetEndpoint(Services.WebFrontend)) { Host = _school!.Domain };
        return new Uri(frontend.Uri, path).ToString();
    }

    [Given("a school in {string} with a teacher who holds the Teacher role")]
    public async Task GivenASchoolWithATeacherWhoHoldsTheTeacherRole(string countryName)
    {
        _school = await SchoolSeeder.CreateSchoolWithTeacherAsync();
    }

    [Given("a school in {string} with a teacher who holds the Teacher role and the Attendance module")]
    public async Task GivenASchoolWithATeacherAndTheAttendanceModule(string countryName)
    {
        _school = await SchoolSeeder.CreateSchoolWithTeacherAsync(withAttendance: true);
    }

    [When("the teacher signs in on the school's domain")]
    public async Task WhenTheTeacherSignsInOnTheSchoolsDomain()
    {
        await Page.GotoAsync(SchoolUrl("/login"));
        var inputs = Page.Locator("input");
        await inputs.Nth(0).FillAsync(_school!.TeacherEmail);
        await inputs.Nth(1).FillAsync(SchoolSeeder.TeacherNewPassword);
        await Page.Locator("button[type=submit]").ClickAsync();
        await Page.WaitForURLAsync(url => !new Uri(url).AbsolutePath.StartsWith("/login", StringComparison.Ordinal));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [When("the teacher opens the {string} page")]
    public async Task WhenTheTeacherOpensThePage(string path)
    {
        await Page.GotoAsync(SchoolUrl(path));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [When("the teacher switches the language to {string}")]
    public async Task WhenTheTeacherSwitchesTheLanguageTo(string languageName)
    {
        await Page.Locator("button[aria-label='Change language']").ClickAsync();
        await Page.GetByRole(AriaRole.Menuitem, new() { Name = languageName }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [Then("the menu shows {string}")]
    public Task ThenTheMenuShows(string label)
        => Assertions.Expect(Page.GetByRole(AriaRole.Link, new() { Name = label, Exact = true }).First).ToBeVisibleAsync();

    [Then("the menu does not show {string}")]
    public Task ThenTheMenuDoesNotShow(string label)
        => Assertions.Expect(Page.GetByRole(AriaRole.Link, new() { Name = label, Exact = true })).ToHaveCountAsync(0);

    [Then("the teacher is on the dashboard")]
    public async Task ThenTheTeacherIsOnTheDashboard()
    {
        await Page.WaitForURLAsync(url => new Uri(url).AbsolutePath == "/");
    }

    [Then("the page direction is right to left")]
    public async Task ThenThePageDirectionIsRightToLeft()
    {
        var direction = await Page.EvaluateAsync<string>("() => document.documentElement.dir");
        direction.ShouldBe("rtl");
    }
}
