using EducationPortal.Web.AcceptanceTests.Seeding;

namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

/// <summary>
/// The school administrator starts a staff exit, sees the automatic departments clear, and completes the exit once Loans is
/// signed off (EDP-54). The school, its HR &amp; Payroll subscription and the teacher are created through the API first.
/// </summary>
[Binding]
public sealed class StaffExitsStepDefinitions(IObjectContainer container)
{
    private const string CampusName = "Main Campus";

    private StaffExitsPage? _exits;

    [BeforeScenario("ExitClearance")]
    public static async Task BeforeExitClearanceScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario, so the school's session stays separate.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(page);
        container.RegisterInstanceAs(new SeededSchoolHolder());
    }

    [AfterScenario("ExitClearance")]
    public static async Task AfterExitClearanceScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    private IPage Page => container.Resolve<IPage>();

    private SeededSchoolHolder Holder => container.Resolve<SeededSchoolHolder>();

    private StaffExitsPage Exits => _exits ??= new StaffExitsPage(Page);

    private string SchoolUrl(string path)
    {
        var frontend = new UriBuilder(AspireSetup.App.GetEndpoint(Services.WebFrontend)) { Host = Holder.School!.Domain };
        return new Uri(frontend.Uri, path).ToString();
    }

    [Given("a school in {string} with a teacher and HR and Payroll enabled")]
    public async Task GivenASchoolWithATeacherAndHrAndPayrollEnabled(string countryName)
    {
        Holder.School = await SchoolSeeder.CreateSchoolWithTeacherAsync(withHrPayroll: true);
    }

    [When("the school administrator signs in on the school's domain")]
    public async Task WhenTheSchoolAdministratorSignsInOnTheSchoolsDomain()
    {
        await Page.GotoAsync(SchoolUrl("/login"));
        var inputs = Page.Locator("input");
        await inputs.Nth(0).FillAsync(Holder.School!.AdministratorEmail);
        await inputs.Nth(1).FillAsync(Holder.School.AdministratorPassword);
        await Page.Locator("button[type=submit]").ClickAsync();
        await Page.WaitForURLAsync(url => !new Uri(url).AbsolutePath.StartsWith("/login", StringComparison.Ordinal));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [When("the school administrator opens the {string} page")]
    public async Task WhenTheSchoolAdministratorOpensThePage(string path)
    {
        await Page.GotoAsync(SchoolUrl(path));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [When("the school administrator starts the exit of {string} with the reason {string}")]
    public Task WhenTheSchoolAdministratorStartsTheExit(string person, string reason)
        => Exits.StartExit(person, CampusName, reason);

    [When("the school administrator signs off the Loans department of {string}")]
    public Task WhenTheSchoolAdministratorSignsOffTheLoansDepartment(string person)
        => Exits.SignOffNextDepartment(person);

    [When("the school administrator completes the exit of {string}")]
    public Task WhenTheSchoolAdministratorCompletesTheExit(string person)
        => Exits.CompleteExit(person);

    [Then("the exit of {string} shows {int} departments cleared")]
    public Task ThenTheExitShowsDepartmentsCleared(string person, int count)
        => Exits.AssertDepartmentsCleared(person, count);

    [Then("the exit of {string} is in progress")]
    public Task ThenTheExitIsInProgress(string person)
        => Exits.AssertStatusShown(person, "In progress");

    [Then("the exit of {string} is completed")]
    public Task ThenTheExitIsCompleted(string person)
        => Exits.AssertStatusShown(person, "Completed");
}
