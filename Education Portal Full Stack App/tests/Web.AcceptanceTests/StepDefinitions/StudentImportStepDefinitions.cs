namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class StudentImportStepDefinitions(StudentImportPage studentImportPage)
{
    [BeforeScenario("StudentImport")]
    public static async Task BeforeStudentImportScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario. The steps reuse the registration and class offering steps.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(new RegisterSchoolPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
        container.RegisterInstanceAs(new AdmissionsPage(page));
        container.RegisterInstanceAs(new ClassOfferingsPage(page));
        container.RegisterInstanceAs(new StudentImportPage(page));
    }

    [AfterScenario("StudentImport")]
    public static async Task AfterStudentImportScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [When("the school administrator opens the student import page")]
    public Task WhenTheSchoolAdministratorOpensTheStudentImportPage()
        => studentImportPage.GotoAsync();

    [When("the school administrator chooses the campus {string} and the file {string}")]
    public Task WhenTheSchoolAdministratorChoosesTheCampusAndTheFile(string campusName, string fileName)
        => studentImportPage.ChooseCampusAndFile(campusName, fileName);

    [When("the school administrator checks the import file")]
    public Task WhenTheSchoolAdministratorChecksTheImportFile()
        => studentImportPage.CheckFile();

    [Then("the import check says {string}")]
    public Task ThenTheImportCheckSays(string summary)
        => studentImportPage.AssertCheckSummary(summary);

    [Then("the import check shows the error {string}")]
    public Task ThenTheImportCheckShowsTheError(string message)
        => studentImportPage.AssertErrorShown(message);

    [Then("the import all button is disabled")]
    public Task ThenTheImportAllButtonIsDisabled()
        => studentImportPage.AssertImportAllDisabled();

    [When("the school administrator imports the checked file")]
    public Task WhenTheSchoolAdministratorImportsTheCheckedFile()
        => studentImportPage.ImportChecked();

    [Then("the import says {string}")]
    public Task ThenTheImportSays(string message)
        => studentImportPage.AssertImportSaid(message);

    [When("the school administrator opens the import history")]
    public Task WhenTheSchoolAdministratorOpensTheImportHistory()
        => studentImportPage.OpenHistory();

    [Then("the import history lists an import with the outcome {string}")]
    public Task ThenTheImportHistoryListsAnImportWithTheOutcome(string outcome)
        => studentImportPage.AssertHistoryOutcome(outcome);
}
