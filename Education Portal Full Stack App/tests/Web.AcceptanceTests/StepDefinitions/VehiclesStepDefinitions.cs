namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class VehiclesStepDefinitions(TransportPage transportPage)
{
    [BeforeScenario("Vehicles")]
    public static async Task BeforeVehiclesScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario. The shared "registered by its administrator" step needs the register
        // and login pages, so they are registered here too.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(page);
        container.RegisterInstanceAs(new RegisterSchoolPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
        container.RegisterInstanceAs(new TransportPage(page));
    }

    [AfterScenario("Vehicles")]
    public static async Task AfterVehiclesScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [When("the school administrator opens the transport page")]
    public Task WhenTheSchoolAdministratorOpensTheTransportPage()
        => transportPage.GotoAsync();

    [When("the school administrator adds the vehicle {string} with {int} seats")]
    public Task WhenTheSchoolAdministratorAddsTheVehicle(string plate, int seats)
        => transportPage.AddVehicle(plate, seats);

    [When("the school administrator changes the seats of {string} to {int}")]
    public Task WhenTheSchoolAdministratorChangesTheSeats(string plate, int seats)
        => transportPage.ChangeSeats(plate, seats);

    [When("the school administrator deletes the vehicle {string}")]
    public Task WhenTheSchoolAdministratorDeletesTheVehicle(string plate)
        => transportPage.DeleteVehicle(plate);

    [When("the school administrator types the plate {string} for a new vehicle and cancels")]
    public Task WhenTheSchoolAdministratorTypesAndCancels(string plate)
        => transportPage.TypeAndCancel(plate);

    [Then("the vehicles list shows {string} with {string} seats")]
    public Task ThenTheVehiclesListShows(string plate, string seats)
        => transportPage.AssertVehicleListed(plate, seats);

    [Then("the vehicles list no longer shows {string}")]
    public Task ThenTheVehiclesListNoLongerShows(string plate)
        => transportPage.AssertVehicleNotListed(plate);

    [Then("the page asks before the changes are lost")]
    public Task ThenThePageAsksBeforeTheChangesAreLost()
        => transportPage.AssertAsksToLeave();
}
