namespace EducationPortal.Web.AcceptanceTests.Pages;

public class ApiTokensPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/settings/api-tokens";

    private ILocator AccessSwitch => Page.GetByRole(AriaRole.Switch, new() { Name = "Allow AI tools to access this school" });

    public async Task SetAccessAsync(bool on)
    {
        await Assertions.Expect(AccessSwitch).ToBeCheckedAsync(new() { Checked = !on });
        await AccessSwitch.ClickAsync();
        await Assertions.Expect(AccessSwitch).ToBeCheckedAsync(new() { Checked = on });
    }

    public async Task CreateTokenAsync(string name, string password)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "New token" }).ClickAsync();
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Name" }).FillAsync(name);
        await Page.GetByLabel("Your password").FillAsync(password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Create token" }).ClickAsync();
    }

    public async Task AssertTokenShownOnceAsync()
    {
        var secret = Page.GetByText("ep_mcp_");
        await Assertions.Expect(secret).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Done" }).ClickAsync();
        await Assertions.Expect(secret).ToHaveCountAsync(0);
    }

    public Task AssertStateAsync(string name, string state) =>
        Assertions.Expect(Row(name)).ToContainTextAsync(state);

    public async Task RevokeAsync(string name)
    {
        await Row(name).GetByRole(AriaRole.Button, new() { Name = "Revoke" }).ClickAsync();
        await Page.GetByRole(AriaRole.Alertdialog).GetByRole(AriaRole.Button, new() { Name = "Revoke" }).ClickAsync();
    }

    public Task AssertOffNoticeAsync() =>
        Assertions.Expect(Page.GetByText("Tokens do not work until it is on").Or(Page.GetByText("switched off for the whole portal"))).ToBeVisibleAsync();

    private ILocator Row(string name) => Page.GetByRole(AriaRole.Row).Filter(new() { HasText = name });
}
