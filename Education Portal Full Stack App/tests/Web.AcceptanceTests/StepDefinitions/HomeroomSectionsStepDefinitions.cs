using EducationPortal.Web.AcceptanceTests.Seeding;

namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

/// <summary>
/// An administrator names a homeroom teacher of a section of a class on a campus (EDP-63). The school, its class and its teacher
/// are created through the API before the scenario (see <see cref="SchoolSeeder"/>).
/// </summary>
[Binding]
public sealed class HomeroomSectionsStepDefinitions(IObjectContainer container)
{
    private SchoolSeeder.SeededSchool? _school;

    [BeforeScenario("HomeroomSections")]
    public static async Task BeforeHomeroomSectionsScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario, so each school's session stays separate.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(page);
    }

    [AfterScenario("HomeroomSections")]
    public static async Task AfterHomeroomSectionsScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    private IPage Page => container.Resolve<IPage>();

    private string SchoolUrl(string path)
    {
        var frontend = new UriBuilder(AspireSetup.App.GetEndpoint(Services.WebFrontend)) { Host = _school!.Domain };
        return new Uri(frontend.Uri, path).ToString();
    }

    [Given("a school in {string} with a class and a teacher")]
    public async Task GivenASchoolWithAClassAndATeacher(string countryName)
    {
        _school = await SchoolSeeder.CreateSchoolWithClassAndTeacherAsync();
    }

    [When("the administrator signs in on the school's domain")]
    public async Task WhenTheAdministratorSignsInOnTheSchoolsDomain()
    {
        await Page.GotoAsync(SchoolUrl("/login"));
        var inputs = Page.Locator("input");
        await inputs.Nth(0).FillAsync(_school!.AdministratorEmail);
        await inputs.Nth(1).FillAsync(_school.AdministratorPassword);
        await Page.Locator("button[type=submit]").ClickAsync();
        await Page.WaitForURLAsync(url => !new Uri(url).AbsolutePath.StartsWith("/login", StringComparison.Ordinal));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [When("the administrator opens the {string} page")]
    public async Task WhenTheAdministratorOpensThePage(string path)
    {
        await Page.GotoAsync(SchoolUrl(path));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [When("the administrator names the teacher as the homeroom teacher of section {string}")]
    public async Task WhenTheAdministratorNamesTheTeacherAsTheHomeroomTeacher(string section)
    {
        // The school has one campus, one class and one teacher, so the first option of each list is the one to choose.
        await PickFirstOptionAsync("Campus");
        await PickFirstOptionAsync("Class");
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Section" }).FillAsync(section);
        await PickFirstOptionAsync("Homeroom teacher");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
    }

    [Then("the message {string} is visible")]
    public Task ThenTheMessageIsVisible(string text)
        => Assertions.Expect(Page.GetByText(text, new() { Exact = true })).ToBeVisibleAsync();

    private async Task PickFirstOptionAsync(string label)
    {
        await Page.GetByRole(AriaRole.Combobox, new() { Name = label }).ClickAsync();
        await Page.GetByRole(AriaRole.Option).First.ClickAsync();
    }
}
