namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The fee concessions of a campus: the list, the decision reason and the row actions (Fees module, EDP-40).</summary>
public class FeeConcessionsPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/fees/concessions";

    public async Task ChooseCampus(string campusName)
    {
        // The top bar has its own campus selector, so the one on the page is named.
        await Page.Locator("app-fee-concessions-page").GetByLabel("Campus").ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = campusName, Exact = true }).ClickAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Propose a concession" })).ToBeVisibleAsync();
    }

    /// <summary>Enters the decision reason and presses the row action. A seeded school has one concession.</summary>
    public async Task Act(string action, string reason)
    {
        await Task.Delay(4000);
        await Page.GetByLabel("Reason for approval, rejection or revocation").FillAsync(reason);
        await Page.GetByRole(AriaRole.Button, new() { Name = action, Exact = true }).ClickAsync();
    }

    public Task AssertMessage(string message)
        => Assertions.Expect(Page.GetByText(message)).ToBeVisibleAsync();
}
