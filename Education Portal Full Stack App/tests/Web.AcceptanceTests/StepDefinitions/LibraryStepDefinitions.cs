namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class LibraryStepDefinitions(LibraryPage libraryPage)
{
    [BeforeScenario("Library")]
    public static async Task BeforeLibraryScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario. The shared "registered by its administrator" step needs the register
        // and login pages, so they are registered here too.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs<IPage>(page);
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(new RegisterSchoolPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
        container.RegisterInstanceAs(new LibraryPage(page));
    }

    [AfterScenario("Library")]
    public static async Task AfterLibraryScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [When("the school administrator opens the library page")]
    public Task WhenTheSchoolAdministratorOpensTheLibraryPage()
        => libraryPage.GotoAsync();

    [When("the school administrator adds the book {string} by {string} in the category {string} with the copy barcodes {string}")]
    public Task WhenTheSchoolAdministratorAddsTheBook(string title, string author, string category, string barcodes)
        => libraryPage.AddBook(title, author, category, barcodes);

    [When("the school administrator saves the loan period of {int} days")]
    public Task WhenTheSchoolAdministratorSavesTheLoanPeriod(int days)
        => libraryPage.SaveLoanPeriod(days);

    [Then("the library catalogue lists the title {string}")]
    public Task ThenTheLibraryCatalogueListsTheTitle(string title)
        => libraryPage.AssertTitleListed(title);

    [Then("the library page shows the message {string}")]
    public Task ThenTheLibraryPageShowsTheMessage(string message)
        => libraryPage.AssertMessageShown(message);
}
