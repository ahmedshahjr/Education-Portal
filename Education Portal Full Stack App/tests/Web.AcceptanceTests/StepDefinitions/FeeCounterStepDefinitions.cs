using System.Globalization;
using EducationPortal.Web.AcceptanceTests.Seeding;

namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class FeeCounterStepDefinitions(FeeCounterPage feeCounterPage, LoginPage loginPage)
{
    private SchoolSeeder.SeededSchool? _school;

    [BeforeScenario("FeeCounter")]
    public static async Task BeforeFeeCounterScenario(IObjectContainer container)
    {
        // A fresh browser context per scenario: each school has its own administrator and session.
        var context = await PlaywrightSetup.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        container.RegisterInstanceAs(context);
        container.RegisterInstanceAs(new FeeCounterPage(page));
        container.RegisterInstanceAs(new LoginPage(page));
    }

    [AfterScenario("FeeCounter")]
    public static async Task AfterFeeCounterScenario(IObjectContainer container)
    {
        await container.Resolve<IBrowserContext>().DisposeAsync();
    }

    [Given("a school with an open fee invoice of 1000")]
    public async Task GivenASchoolWithAnOpenFeeInvoice()
    {
        // The seeder bills one student 1000 for April 2026 (its fee schedule for Class 1).
        _school = await SchoolSeeder.CreateSchoolWithTeacherAsync(withFees: true);
        await SchoolSeeder.SeedOpenFeeInvoiceAsync(_school);

        await loginPage.GotoAsync();
        await loginPage.SetEmail(_school.AdministratorEmail);
        await loginPage.SetPassword(_school.AdministratorPassword);
        await loginPage.ClickLogin();
        await loginPage.AssertAccountMenuVisible();
    }

    [When("the school administrator opens the fee counter for its campus")]
    public async Task WhenTheSchoolAdministratorOpensTheFeeCounter()
    {
        await feeCounterPage.GotoAsync();
        await feeCounterPage.ChooseCampus("Main Campus");
    }

    [When("the school administrator takes a payment of {int} received today")]
    public Task WhenTheSchoolAdministratorTakesAPaymentReceivedToday(int amount)
        => feeCounterPage.TakePayment(amount, DateOnly.FromDateTime(DateTime.Today));

    [When("the school administrator enters the payment amount {int}")]
    public Task WhenTheSchoolAdministratorEntersThePaymentAmount(int amount)
        => feeCounterPage.FillAmount(amount);

    [Then("the counter shows that a receipt was issued")]
    public Task ThenTheCounterShowsThatAReceiptWasIssued()
        => feeCounterPage.AssertReceiptIssued();

    [Then("the counter shows that the amount is more than the balance")]
    public Task ThenTheCounterShowsThatTheAmountIsMoreThanTheBalance()
        => feeCounterPage.AssertOverBalanceShown();
}
