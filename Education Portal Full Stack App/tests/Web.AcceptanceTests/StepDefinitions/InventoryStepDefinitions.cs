namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class InventoryStepDefinitions(InventoryPage inventoryPage)
{
    [BeforeScenario("Inventory")]
    public static async Task BeforeInventoryScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario. The shared "registered by its administrator" step needs the register
        // and login pages, so they are registered here too.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs<IPage>(page);
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(new RegisterSchoolPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
        container.RegisterInstanceAs(new InventoryPage(page));
    }

    [AfterScenario("Inventory")]
    public static async Task AfterInventoryScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [When("the school administrator opens the inventory page")]
    public Task WhenTheSchoolAdministratorOpensTheInventoryPage()
        => inventoryPage.GotoAsync();

    [When("the school administrator registers the asset with the serial number {string} named {string} in the category {string}")]
    public Task WhenTheSchoolAdministratorRegistersTheAsset(string serialNumber, string name, string category)
        => inventoryPage.RegisterAsset(serialNumber, name, category);

    [Then("the asset register shows the serial number {string}")]
    public Task ThenTheAssetRegisterShowsTheSerialNumber(string serialNumber)
        => inventoryPage.AssertSerialNumberListed(serialNumber);

    [When("the school administrator opens the asset with the serial number {string}")]
    public Task WhenTheSchoolAdministratorOpensTheAsset(string serialNumber)
        => inventoryPage.OpenAsset(serialNumber);

    [Then("the asset has its own page named {string}")]
    public Task ThenTheAssetHasItsOwnPage(string name)
        => inventoryPage.AssertAssetPageShown(name);

    [Then("the inventory page shows the error {string}")]
    public Task ThenTheInventoryPageShowsTheError(string message)
        => inventoryPage.AssertErrorShown(message);
}
