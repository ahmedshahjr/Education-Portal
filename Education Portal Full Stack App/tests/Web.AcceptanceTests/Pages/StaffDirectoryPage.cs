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
        await Page.GetByRole(AriaRole.Button, new() { Name = "Onboard", Exact = true }).ClickAsync();
    }

    public Task AssertWeeklyPeriods(int weeklyPeriods)
        => Assertions.Expect(Page.Locator("dt", new() { HasText = "Maximum weekly periods" })
            .Locator("xpath=following-sibling::dd[1]")).ToHaveTextAsync(weeklyPeriods.ToString());
}
