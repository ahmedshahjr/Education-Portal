namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The fee concessions of a campus: the list, the row actions and the dialog that asks for their reason (Fees module, EDP-40).</summary>
public class FeeConcessionsPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/fees/concessions";

    public async Task ChooseCampus(string campusName)
    {
        // The top bar has its own campus selector, so the one on the page is named.
        await Page.Locator("app-fee-concessions-page").GetByLabel("Campus").ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = campusName, Exact = true }).ClickAsync();
        await Assertions.Expect(Page.Locator("app-fee-concessions-page").GetByRole(AriaRole.Heading, new() { Name = "Concessions", Exact = true })).ToBeVisibleAsync();
    }

    /// <summary>Presses the row action and gives the reason its dialog asks for. A seeded school has one concession.</summary>
    public async Task Act(string action, string reason)
    {
        await Task.Delay(4000);
        await Page.GetByRole(AriaRole.Button, new() { Name = action, Exact = true }).ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog);
        await dialog.GetByLabel("Reason").FillAsync(reason);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
    }

    public Task AssertMessage(string message)
        => Assertions.Expect(Page.GetByText(message)).ToBeVisibleAsync();
}
