namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class StudentAdmissionStepDefinitions(
    RegisterSchoolPage registerSchoolPage,
    LoginPage loginPage,
    StudentAdmissionPage studentAdmissionPage)
{
    private const string AdministratorPassword = "Admission-Scenario-Only-2026!";

    [BeforeScenario("StudentAdmission")]
    public static async Task BeforeStudentAdmissionScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario: each school has its own administrator and session.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(new RegisterSchoolPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
        container.RegisterInstanceAs(new StudentAdmissionPage(page));
    }

    [AfterScenario("StudentAdmission")]
    public static async Task AfterStudentAdmissionScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [Given("a school in Pakistan registered by its administrator")]
    public async Task GivenASchoolInPakistanRegisteredByItsAdministrator()
    {
        var email = $"admission-{Guid.NewGuid():N}@example.test";
        await registerSchoolPage.RegisterAsync("Scenario School", "Pakistan", email, AdministratorPassword);

        await loginPage.GotoAsync();
        await loginPage.SetEmail(email);
        await loginPage.SetPassword(AdministratorPassword);
        await loginPage.ClickLogin();
        await loginPage.AssertAccountMenuVisible();
    }

    [When("the school administrator opens the student admission form")]
    public Task WhenTheSchoolAdministratorOpensTheStudentAdmissionForm()
        => studentAdmissionPage.GotoAsync();

    [Then("the identity document choices include {string}")]
    public Task ThenTheIdentityDocumentChoicesInclude(string documentName)
        => studentAdmissionPage.AssertDocumentChoiceOffered(documentName);

    [When("the school administrator chooses the identity document {string} with the number {string}")]
    public Task WhenTheSchoolAdministratorChoosesTheIdentityDocumentWithTheNumber(string documentName, string number)
        => studentAdmissionPage.ChooseDocumentAndNumber(documentName, number);

    [Then("the identity number shows the format error")]
    public Task ThenTheIdentityNumberShowsTheFormatError()
        => studentAdmissionPage.AssertNumberFormatErrorShown();

    [Then("the admit student button is disabled")]
    public Task ThenTheAdmitStudentButtonIsDisabled()
        => studentAdmissionPage.AssertAdmitButtonDisabled();
}
