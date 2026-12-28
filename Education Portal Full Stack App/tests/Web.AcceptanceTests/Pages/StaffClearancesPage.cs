namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The staff clearances screen (HR &amp; Payroll, EDP-53): record a clearance, then verify it with an expiry date.</summary>
public class StaffClearancesPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/staff-clearances";

    public async Task RecordClearance(string person)
    {
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Staff member", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = person, Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Record clearance", Exact = true }).ClickAsync();
    }

    public async Task VerifyClearance(string person, string expiryDate)
    {
        await Row(person).GetByRole(AriaRole.Button, new() { Name = "Update", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Status", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = "Verified", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Expiry date", Exact = true }).FillAsync(expiryDate);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save status", Exact = true }).ClickAsync();
    }

    public Task AssertStatusShown(string person, string status)
        => Assertions.Expect(Row(person).GetByText(status, new() { Exact = true }).First).ToBeVisibleAsync();

    private ILocator Row(string person) => Page.Locator("table tbody tr").Filter(new() { HasText = person });
}
