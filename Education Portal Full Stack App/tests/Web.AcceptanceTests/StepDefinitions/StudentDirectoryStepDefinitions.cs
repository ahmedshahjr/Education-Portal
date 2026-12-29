namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class StudentDirectoryStepDefinitions(StudentDirectoryPage studentDirectoryPage)
{
    [BeforeScenario("StudentDirectory")]
    public static async Task BeforeStudentDirectoryScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario. The steps reuse the registration, admissions and class offering pages.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(page);
        container.RegisterInstanceAs(new RegisterSchoolPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
        container.RegisterInstanceAs(new AdmissionsPage(page));
        container.RegisterInstanceAs(new ClassOfferingsPage(page));
        container.RegisterInstanceAs(new StudentDirectoryPage(page));
    }

    [AfterScenario("StudentDirectory")]
    public static async Task AfterStudentDirectoryScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [When("the school administrator opens the students directory")]
    public Task WhenTheSchoolAdministratorOpensTheStudentsDirectory()
        => studentDirectoryPage.GotoAsync();

    [Then("the students directory lists the student {string}")]
    public Task ThenTheStudentsDirectoryListsTheStudent(string fullName)
        => studentDirectoryPage.AssertStudentListed(fullName);

    [When("the school administrator opens the student {string} from the directory")]
    public Task WhenTheSchoolAdministratorOpensTheStudent(string fullName)
        => studentDirectoryPage.OpenStudent(fullName);

    [Then("the page of the student {string} survives a reload and leads back to the list")]
    public Task ThenTheStudentPageSurvivesAReload(string fullName)
        => studentDirectoryPage.AssertStudentPageSurvivesReload(fullName);
}
