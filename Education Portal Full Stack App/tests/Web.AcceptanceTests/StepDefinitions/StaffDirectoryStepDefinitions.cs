namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

/// <summary>
/// The staff directory, onboarding and profile (EDP-52). The school and its sign-in come from the shared steps in
/// StaffExitsStepDefinitions, which read the school from the per-scenario SeededSchoolHolder.
/// </summary>
[Binding]
public sealed class StaffDirectoryStepDefinitions(IObjectContainer container)
{
    private const string CampusName = "Main Campus";

    private StaffDirectoryPage? _staff;

    [BeforeScenario("StaffDirectory")]
    public static async Task BeforeStaffDirectoryScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario, so the school's session stays separate.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(page);
        container.RegisterInstanceAs(new SeededSchoolHolder());
    }

    [AfterScenario("StaffDirectory")]
    public static async Task AfterStaffDirectoryScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    private IPage Page => container.Resolve<IPage>();

    private StaffDirectoryPage Staff => _staff ??= new StaffDirectoryPage(Page);

    [Then("the staff directory shows the empty state {string}")]
    public Task ThenTheStaffDirectoryShowsTheEmptyState(string title)
        => Staff.AssertEmptyState(title);

    [When("the school administrator onboards {string} as a teaching staff member with {int} weekly periods")]
    public Task WhenTheSchoolAdministratorOnboardsTeachingStaff(string person, int weeklyPeriods)
        => Staff.OnboardTeachingStaff(person, CampusName, weeklyPeriods);

    [Then("the staff directory lists {string} with the track {string}")]
    public Task ThenTheStaffDirectoryListsThePerson(string name, string track)
        => Staff.AssertRow(name, track);

    [When("the school administrator opens the profile of {string}")]
    public Task WhenTheSchoolAdministratorOpensTheProfile(string name)
        => Staff.OpenRow(name);

    [Then("the staff profile shows the maximum weekly periods {int}")]
    public Task ThenTheStaffProfileShowsTheWeeklyPeriods(int weeklyPeriods)
        => Staff.AssertWeeklyPeriods(weeklyPeriods);
}
