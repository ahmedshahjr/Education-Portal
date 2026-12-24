using EducationPortal.Web.AcceptanceTests.Pages;
using EducationPortal.Web.AcceptanceTests.Seeding;

namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

/// <summary>
/// The staff attendance register and the staff clearances screen (EDP-56 and EDP-53). The school, its HR &amp; Payroll
/// subscription and the teacher come from the shared steps in StaffExitsStepDefinitions and the sign-in and page steps, so
/// this class only adds the steps that are new to these two screens.
/// </summary>
[Binding]
public sealed class StaffScreensStepDefinitions(IObjectContainer container)
{
    [BeforeScenario("StaffAttendance")]
    public static async Task BeforeStaffAttendanceScenario(IObjectContainer container)
        => await RegisterScenarioAsync(container);

    [BeforeScenario("StaffClearances")]
    public static async Task BeforeStaffClearancesScenario(IObjectContainer container)
        => await RegisterScenarioAsync(container);

    [AfterScenario("StaffAttendance")]
    public static async Task AfterStaffAttendanceScenario(IObjectContainer container)
        => await container.Resolve<IBrowserContext>().DisposeAsync();

    [AfterScenario("StaffClearances")]
    public static async Task AfterStaffClearancesScenario(IObjectContainer container)
        => await container.Resolve<IBrowserContext>().DisposeAsync();

    private static async Task RegisterScenarioAsync(IObjectContainer container)
    {
        // A fresh browser context per scenario, so the school's session stays separate.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(page);
        container.RegisterInstanceAs(new SeededSchoolHolder());
    }

    private IPage Page => container.Resolve<IPage>();

    [When("the school administrator records the mark {string} for {string} with the remarks {string}")]
    public Task WhenTheSchoolAdministratorRecordsTheMark(string status, string person, string remarks)
        => new StaffAttendancePage(Page).RecordMark(person, status, remarks);

    [Then("the register shows {string} as {string} with {string}")]
    public Task ThenTheRegisterShowsTheMark(string person, string status, string remarks)
        => new StaffAttendancePage(Page).AssertRegisterRow(person, status, remarks);

    [When("the school administrator records a clearance for {string}")]
    public Task WhenTheSchoolAdministratorRecordsAClearance(string person)
        => new StaffClearancesPage(Page).RecordClearance(person);

    [When("the school administrator verifies the clearance of {string} until {string}")]
    public Task WhenTheSchoolAdministratorVerifiesTheClearance(string person, string expiryDate)
        => new StaffClearancesPage(Page).VerifyClearance(person, expiryDate);

    [Then("the clearance list shows {string} as {string}")]
    public Task ThenTheClearanceListShowsTheStatus(string person, string status)
        => new StaffClearancesPage(Page).AssertStatusShown(person, status);
}
