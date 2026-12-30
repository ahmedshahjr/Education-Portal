using Microsoft.Playwright;

namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The staff directory, onboarding and profile screens (EDP-52). Needs HR &amp; Payroll on the school.</summary>
public class StaffDirectoryPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/staff";

    public Task AssertEmptyState(string title)
        => Assertions.Expect(Page.GetByText(title, new() { Exact = true })).ToBeVisibleAsync();

    public Task AssertRow(string name, string track)
        => Assertions.Expect(Page.Locator("tr", new() { HasText = name }).Filter(new() { HasText = track })).ToBeVisibleAsync();

    public async Task OpenRow(string name)
        => await Page.Locator("tr", new() { HasText = name }).First.ClickAsync();

    public async Task OnboardTeachingStaff(string person, string campusName, int weeklyPeriods)
    {
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Person", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = person, Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Primary campus", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = campusName, Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Track", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = "Teaching", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Date of birth", Exact = true }).FillAsync("1990-01-15");
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Joining date", Exact = true }).FillAsync("2026-01-05");
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Highest qualification", Exact = true }).FillAsync("B.Ed");
        await Page.GetByRole(AriaRole.Spinbutton, new() { Name = "Maximum weekly periods", Exact = true }).FillAsync(weeklyPeriods.ToString());
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
    }

    public async Task AssertWeeklyPeriods(int weeklyPeriods)
    {
        await OpenTab("Teaching profile");
        await Assertions.Expect(Page.Locator("dt", new() { HasText = "Maximum weekly periods" })
            .Locator("xpath=following-sibling::dd[1]")).ToHaveTextAsync(weeklyPeriods.ToString());
    }

    public async Task OpenTab(string name)
        => await Page.GetByRole(AriaRole.Tab, new() { Name = name, Exact = true }).ClickAsync();

    public async Task RequestSalary(decimal amount)
    {
        await OpenTab("Compensation and bank");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Request change", Exact = true }).ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog);
        await dialog.GetByRole(AriaRole.Spinbutton, new() { Name = "New monthly salary" }).FillAsync(amount.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
    }

    public Task AssertSalaryChange(decimal amount, string status)
        => Assertions.Expect(Page.Locator("li", new() { HasText = amount.ToString("0", System.Globalization.CultureInfo.InvariantCulture) })
            .Filter(new() { HasText = status })).ToBeVisibleAsync();

    public async Task SaveBankAccount(string iban)
    {
        await OpenTab("Compensation and bank");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Change ID or bank account", Exact = true }).ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog);
        await dialog.GetByRole(AriaRole.Textbox, new() { Name = "Bank account (IBAN)", Exact = true }).FillAsync(iban);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
    }

    public Task AssertClearanceStanding(string standing)
        => Assertions.Expect(Page.Locator("tbody tr", new() { HasText = standing }).First).ToBeVisibleAsync();

    public Task AssertExitStatus(string status)
        => Assertions.Expect(Page.GetByText(status, new() { Exact = true })).ToBeVisibleAsync();

    public Task AssertBankAccountEndsWith(string last4)
        => Assertions.Expect(Page.GetByText($"Bank account ending in {last4}")).ToBeVisibleAsync();
}
