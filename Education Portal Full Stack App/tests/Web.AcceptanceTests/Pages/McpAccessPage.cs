namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The portal owner's switches for AI tool access.</summary>
public class McpAccessPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/settings/ai-access";

    public async Task SwitchPortalOnAsync()
    {
        await GotoAsync();
        var portal = Page.GetByRole(AriaRole.Switch).First;
        await Assertions.Expect(portal).ToBeVisibleAsync();
        if (!await portal.IsCheckedAsync())
        {
            // Wait for the save: closing the browser context would abort it.
            await Page.RunAndWaitForResponseAsync(
                () => portal.ClickAsync(),
                r => r.Url.EndsWith("/api/McpSettings/platform", StringComparison.Ordinal) && r.Request.Method == "PUT" && r.Ok);
        }

        await Assertions.Expect(portal).ToBeCheckedAsync();
    }
}
