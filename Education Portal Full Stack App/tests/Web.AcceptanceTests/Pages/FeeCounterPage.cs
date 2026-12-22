using System.Globalization;

namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The counter that takes a fee payment against a campus's open invoice (Fees module, EDP-42).</summary>
public class FeeCounterPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/fees/counter";

    public async Task ChooseCampus(string campusName)
    {
        await Page.GetByLabel("Campus").ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = campusName, Exact = true }).ClickAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Take a payment" })).ToBeVisibleAsync();
    }

    /// <summary>Picks the open invoice of the campus, the only one a seeded school has.</summary>
    public async Task ChooseOpenInvoice()
    {
        await Page.GetByLabel("Invoice").ClickAsync();
        await Page.GetByRole(AriaRole.Option).First.ClickAsync();
    }

    public async Task TakePayment(decimal amount, DateOnly receivedOn)
    {
        await ChooseOpenInvoice();
        await FillAmount(amount);
        await Page.GetByLabel("Received on").FillAsync(receivedOn.ToString("M/d/yyyy", CultureInfo.InvariantCulture));
        await Page.GetByRole(AriaRole.Button, new() { Name = "Take payment" }).ClickAsync();
    }

    public async Task FillAmount(decimal amount)
    {
        await ChooseOpenInvoice();
        await Page.GetByLabel("Amount").FillAsync(amount.ToString(CultureInfo.InvariantCulture));
    }

    public Task AssertReceiptIssued()
        => Assertions.Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync("was issued");

    public Task AssertOverBalanceShown()
        => Assertions.Expect(Page.GetByText("The amount is more than the balance of the invoice.")).ToBeVisibleAsync();
}
