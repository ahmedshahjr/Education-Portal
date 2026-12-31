namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class StudentAdmissionStepDefinitions(
    RegisterSchoolPage registerSchoolPage,
    LoginPage loginPage,
    StudentAdmissionPage studentAdmissionPage,
    PersonPage personPage)
{
    internal const string AdministratorPassword = "Admission-Scenario-Only-2026!";

    [BeforeScenario("StudentAdmission", "PeopleIdentity", "LayoutSmoke", "McpTokens")]
    public static async Task BeforeStudentAdmissionScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario: each school has its own administrator and session.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(new RegisterSchoolPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
        container.RegisterInstanceAs(new StudentAdmissionPage(page));
        container.RegisterInstanceAs(new PersonPage(page));
        container.RegisterInstanceAs(new LayoutPage(page));
        container.RegisterInstanceAs(new ApiTokensPage(page));
    }

    [AfterScenario("StudentAdmission or PeopleIdentity or LayoutSmoke or McpTokens")]
    public static async Task AfterStudentAdmissionScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [Given("a school in {string} registered by its administrator")]
    public async Task GivenASchoolRegisteredByItsAdministrator(string countryName)
    {
        var email = $"admission-{Guid.NewGuid():N}@example.test";
        await registerSchoolPage.RegisterAsync("Scenario School", countryName, email, AdministratorPassword);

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

    [Then("the identity document choices do not include {string}")]
    public Task ThenTheIdentityDocumentChoicesDoNotInclude(string documentName)
        => studentAdmissionPage.AssertDocumentChoiceAbsent(documentName);

    [When("the school administrator chooses the identity document {string} with the number {string}")]
    public Task WhenTheSchoolAdministratorChoosesTheIdentityDocumentWithTheNumber(string documentName, string number)
        => studentAdmissionPage.ChooseDocumentAndNumber(documentName, number);

    [Then("the identity number shows the format error")]
    public Task ThenTheIdentityNumberShowsTheFormatError()
        => studentAdmissionPage.AssertNumberFormatErrorShown();

    [Then("the student cannot be admitted while the number is wrong")]
    public Task ThenTheStudentCannotBeAdmittedWhileTheNumberIsWrong()
        => studentAdmissionPage.AssertAdmitRefused();

    [When("the school administrator opens the add person form")]
    public Task WhenTheSchoolAdministratorOpensTheAddPersonForm()
        => personPage.GotoAsync();

    [Then("the person form identity document choices include {string}")]
    public Task ThenThePersonFormIdentityDocumentChoicesInclude(string documentName)
        => personPage.AssertDocumentChoiceOffered(documentName);

    [When("the school administrator enters the person identity document {string} with the number {string}")]
    public Task WhenTheSchoolAdministratorEntersThePersonIdentityDocumentWithTheNumber(string documentName, string number)
        => personPage.EnterDocumentAndNumber(documentName, number);

    [Then("the person form identity number shows the format error")]
    public Task ThenThePersonFormIdentityNumberShowsTheFormatError()
        => personPage.AssertNumberFormatErrorShown();
}
