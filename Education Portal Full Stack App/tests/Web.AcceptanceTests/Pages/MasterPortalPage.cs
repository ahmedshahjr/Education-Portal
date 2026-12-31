namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>A master portal screen, opened by its path after sign-in on the master address.</summary>
public class MasterPortalPage(IPage page) : BasePage(page)
{
    public override string PagePath => BaseUrl;

    public Task OpenAsync(string path)
        => Page.GotoAsync($"{BaseUrl}{path}");

    public Task AssertHeadingVisible(string heading)
        => Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Name = heading, Exact = true }).First).ToBeVisibleAsync();

    public Task AssertUrlPathIs(string path)
        => Assertions.Expect(Page).ToHaveURLAsync($"{BaseUrl}{path}");

    public Task AssertSignInFormVisible()
        => Assertions.Expect(Page.Locator("#identifier")).ToBeVisibleAsync();

    /// <summary>Ticks one value in the filter dropdown on a column's header, then closes it.</summary>
    public async Task TickColumnFilter(string column, string value)
    {
        await Page.GetByRole(AriaRole.Combobox, new() { Name = $"Filter by {column}", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = value, Exact = true }).ClickAsync();
        await Page.Keyboard.PressAsync("Escape");
    }

    public Task ClearColumnFilters()
        => Page.GetByRole(AriaRole.Button, new() { Name = "Clear filters", Exact = true }).ClickAsync();

    public Task AssertListed(string text)
        => Assertions.Expect(ListRow(text)).ToBeVisibleAsync();

    public Task AssertNotListed(string text)
        => Assertions.Expect(ListRow(text)).ToHaveCountAsync(0);

    private ILocator ListRow(string text)
        => Page.Locator("tbody tr").Filter(new() { Has = Page.GetByRole(AriaRole.Cell, new() { Name = text, Exact = true }) });
}
