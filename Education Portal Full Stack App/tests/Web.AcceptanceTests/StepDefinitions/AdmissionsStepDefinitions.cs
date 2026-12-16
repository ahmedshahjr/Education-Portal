namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class AdmissionsStepDefinitions(AdmissionsPage admissionsPage)
{
    [BeforeScenario("Admissions")]
    public static async Task BeforeAdmissionsScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario, as the student admission scenarios do. The shared "registered by its
        // administrator" step needs the register and login pages, so they are registered here too.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(new RegisterSchoolPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
        container.RegisterInstanceAs(new AdmissionsPage(page));
    }

    [AfterScenario("Admissions")]
    public static async Task AfterAdmissionsScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [When("the school administrator opens the admission enquiries page")]
    public Task WhenTheSchoolAdministratorOpensTheAdmissionEnquiriesPage()
        => admissionsPage.GotoAsync();

    [When("the school administrator records a phone enquiry for the child {string} with the parent {string} and the phone {string}")]
    public Task WhenTheSchoolAdministratorRecordsAPhoneEnquiry(string childName, string parentName, string phone)
        => admissionsPage.RecordPhoneEnquiry(childName, parentName, phone);

    [Then("the admission enquiries list shows the child {string}")]
    public Task ThenTheAdmissionEnquiriesListShowsTheChild(string childName)
        => admissionsPage.AssertEnquiryListed(childName);

    [Then("the admission enquiry form shows the phone format error")]
    public Task ThenTheAdmissionEnquiryFormShowsThePhoneFormatError()
        => admissionsPage.AssertPhoneFormatErrorShown();

    [Then("the admission enquiries list does not show the child {string}")]
    public Task ThenTheAdmissionEnquiriesListDoesNotShowTheChild(string childName)
        => admissionsPage.AssertEnquiryNotListed(childName);
}
