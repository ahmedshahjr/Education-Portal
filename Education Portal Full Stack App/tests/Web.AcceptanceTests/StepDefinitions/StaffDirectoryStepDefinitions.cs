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

    [When("the school administrator requests a monthly salary of {int} on the compensation tab")]
    public Task WhenTheSchoolAdministratorRequestsASalary(int amount)
        => Staff.RequestSalary(amount);

    [Then("the salary changes list shows {int} as pending")]
    public Task ThenTheSalaryChangesListShowsAPendingChange(int amount)
        => Staff.AssertSalaryChange(amount, "Pending");

    [When("the school administrator saves the bank account {string}")]
    public Task WhenTheSchoolAdministratorSavesTheBankAccount(string iban)
        => Staff.SaveBankAccount(iban);

    [When("the school administrator opens the {string} tab")]
    public Task WhenTheSchoolAdministratorOpensTheTab(string name)
        => Staff.OpenTab(name);

    [Then("the clearances tab shows a clearance with standing {string}")]
    public Task ThenTheClearancesTabShowsTheStanding(string standing)
        => Staff.AssertClearanceStanding(standing);

    [Then("the exit tab shows the status {string}")]
    public Task ThenTheExitTabShowsTheStatus(string status)
        => Staff.AssertExitStatus(status);

    [Then("the bank account shows it ends in {string}")]
    public Task ThenTheBankAccountEndsIn(string last4)
        => Staff.AssertBankAccountEndsWith(last4);
}
