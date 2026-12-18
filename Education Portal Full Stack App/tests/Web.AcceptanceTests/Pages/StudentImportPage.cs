using Microsoft.Playwright;

namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The student import page (EDP-32) and its history, opened by the school administrator.</summary>
public class StudentImportPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/student-import";

    public async Task ChooseCampusAndFile(string campusName, string fileName)
    {
        await Page.GetByLabel("Campus", new() { Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = campusName, Exact = true }).ClickAsync();
        // The fixture is a small workbook kept with the tests and copied next to the test assembly.
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName);
        await Page.Locator("input[type=file]").SetInputFilesAsync(path);
    }

    public Task CheckFile()
        => Page.GetByRole(AriaRole.Button, new() { Name = "Check the file", Exact = true }).ClickAsync();

    public Task ImportChecked()
        => Page.GetByRole(AriaRole.Button, new() { Name = "Import all students", Exact = true }).ClickAsync();

    public Task AssertCheckSummary(string summary)
        => Assertions.Expect(Page.GetByText(summary, new() { Exact = true })).ToBeVisibleAsync();

    public Task AssertErrorShown(string message)
        => Assertions.Expect(Page.GetByText(message, new() { Exact = true })).ToBeVisibleAsync();

    public Task AssertImportAllDisabled()
        => Assertions.Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Import all students", Exact = true })).ToBeDisabledAsync();

    public Task AssertImportSaid(string message)
        => Assertions.Expect(Page.GetByText(message, new() { Exact = true })).ToBeVisibleAsync();

    public async Task OpenHistory()
        => await Page.GotoAsync($"{BaseUrl}/student-import/history");

    public Task AssertHistoryOutcome(string outcome)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = outcome, Exact = true })).ToBeVisibleAsync();
}
