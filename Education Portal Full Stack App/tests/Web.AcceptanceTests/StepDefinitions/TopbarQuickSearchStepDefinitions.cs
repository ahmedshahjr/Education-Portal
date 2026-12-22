using EducationPortal.Web.AcceptanceTests.Seeding;

namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

/// <summary>
/// The topbar quick-jump search, the shortcuts grid and the account menu, as a teacher (a school user with the Teacher
/// role) sees them. The school and the teacher are created through the API before each scenario (see <see cref="SchoolSeeder"/>).
/// </summary>
[Binding]
public sealed class TopbarQuickSearchStepDefinitions(IObjectContainer container)
{
    [BeforeScenario("TopbarQuickSearch")]
    public static async Task BeforeTopbarQuickSearchScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario, so each school's session stays separate.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(page);
        container.RegisterInstanceAs(new SeededSchoolHolder());
    }

    [AfterScenario("TopbarQuickSearch")]
    public static async Task AfterTopbarQuickSearchScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    private IPage Page => container.Resolve<IPage>();

    private SeededSchoolHolder Holder => container.Resolve<SeededSchoolHolder>();

    private string SchoolUrl(string path)
    {
        var frontend = new UriBuilder(AspireSetup.App.GetEndpoint(Services.WebFrontend)) { Host = Holder.School!.Domain };
        return new Uri(frontend.Uri, path).ToString();
    }

    private ILocator QuickSearchInput => Page.GetByRole(AriaRole.Combobox, new() { Name = "Search screens" });

    [Given("a school in {string} with a teacher for quick search")]
    public async Task GivenASchoolWithATeacherForQuickSearch(string countryName)
    {
        Holder.School = await SchoolSeeder.CreateSchoolWithTeacherAsync();
    }

    [When("the quick-search teacher signs in on the school's domain")]
    public async Task WhenTheQuickSearchTeacherSignsIn()
    {
        await Page.GotoAsync(SchoolUrl("/login"));
        var inputs = Page.Locator("input");
        await inputs.Nth(0).FillAsync(Holder.School!.TeacherEmail);
        await inputs.Nth(1).FillAsync(SchoolSeeder.TeacherNewPassword);
        await Page.Locator("button[type=submit]").ClickAsync();
        await Page.WaitForURLAsync(url => !new Uri(url).AbsolutePath.StartsWith("/login", StringComparison.Ordinal));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [When("the quick-search teacher opens the quick search")]
    public async Task WhenTheQuickSearchTeacherOpensTheQuickSearch()
    {
        await Page.Locator("button[aria-label='Search screens']").ClickAsync();
        await Assertions.Expect(QuickSearchInput).ToBeFocusedAsync();
    }

    [When("the quick-search teacher types {string}")]
    public Task WhenTheQuickSearchTeacherTypes(string text) => QuickSearchInput.FillAsync(text);

    [When("the quick-search teacher presses {string}")]
    public Task WhenTheQuickSearchTeacherPresses(string key) => QuickSearchInput.PressAsync(key);

    [When("the quick-search teacher opens the quick shortcuts")]
    public Task WhenTheQuickSearchTeacherOpensTheShortcuts()
        => Page.Locator("button[aria-label='Quick shortcuts']").ClickAsync();

    [When("the quick-search teacher opens the account menu")]
    public Task WhenTheQuickSearchTeacherOpensTheAccountMenu()
        => Page.Locator("button[aria-label='Account menu']").ClickAsync();

    [When("the quick-search teacher chooses {string}")]
    public async Task WhenTheQuickSearchTeacherChooses(string label)
    {
        // A menu item is a link in the account menu, and a button on the change-password page.
        var item = Page.GetByRole(AriaRole.Menuitem, new() { Name = label, Exact = true });
        if (await item.CountAsync() > 0)
        {
            await item.ClickAsync();
        }
        else
        {
            await Page.GetByRole(AriaRole.Button, new() { Name = label, Exact = true }).ClickAsync();
        }
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [Then("the quick-search teacher is on the {string} page")]
    public async Task ThenTheQuickSearchTeacherIsOnThePage(string path)
    {
        await Page.WaitForURLAsync(url => new Uri(url).AbsolutePath == path);
    }

    [Then("the quick search says no screens match")]
    public Task ThenTheQuickSearchSaysNoScreensMatch()
        => Assertions.Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync("No screens match your search.");

    [Then("the quick shortcuts button is visible")]
    public Task ThenTheQuickShortcutsButtonIsVisible()
        => Assertions.Expect(Page.Locator("button[aria-label='Quick shortcuts']")).ToBeVisibleAsync();

    [Then("the quick shortcuts list shows {string}")]
    public Task ThenTheQuickShortcutsListShows(string label)
        => Assertions.Expect(Page.GetByRole(AriaRole.Menuitem, new() { Name = label })).ToBeVisibleAsync();

    [Then("the quick shortcuts list does not show {string}")]
    public Task ThenTheQuickShortcutsListDoesNotShow(string label)
        => Assertions.Expect(Page.GetByRole(AriaRole.Menuitem, new() { Name = label })).ToHaveCountAsync(0);
}
