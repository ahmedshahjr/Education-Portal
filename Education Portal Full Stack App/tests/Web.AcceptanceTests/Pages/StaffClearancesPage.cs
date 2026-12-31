namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The staff clearances screen (HR &amp; Payroll, EDP-53): record a clearance, then verify it with an expiry date.</summary>
public class StaffClearancesPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/staff-clearances";

    public async Task RecordClearance(string person)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Record clearance", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Combobox, new() { Name = "Staff member" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = person, Exact = true }).ClickAsync();
        await Save();
    }

    public async Task VerifyClearance(string person, string expiryDate)
    {
        await Row(person).GetByRole(AriaRole.Button, new() { Name = "Update " }).ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog);
        await dialog.GetByRole(AriaRole.Combobox, new() { Name = "Status" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = "Verified", Exact = true }).ClickAsync();
        await dialog.GetByRole(AriaRole.Textbox, new() { Name = "Expiry date" }).FillAsync(expiryDate);
        await Save();
    }

    public Task AssertStatusShown(string person, string status)
        => Assertions.Expect(Row(person).GetByText(status, new() { Exact = true }).First).ToBeVisibleAsync();

    private Task Save()
        => Page.GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();

    private ILocator Row(string person) => Page.Locator("table tbody tr").Filter(new() { HasText = person });
}
