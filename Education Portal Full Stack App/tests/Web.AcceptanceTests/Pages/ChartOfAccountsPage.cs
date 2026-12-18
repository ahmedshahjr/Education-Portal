namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's chart of accounts (EDP-44), opened after the school administrator signs in.</summary>
public class ChartOfAccountsPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/chart-of-accounts";

    public Task AddStandardChartAsync()
        => Page.GetByRole(AriaRole.Button, new() { Name = "Add standard chart" }).ClickAsync();

    public async Task AddTopLevelAccountAsync(string code, string name, string type)
    {
        await Page.GetByLabel("Number").FillAsync(code);
        await Page.GetByLabel("Name").FillAsync(name);
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Type" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = type, Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Add account" }).ClickAsync();
    }

    public Task AssertAccountListedAsync(string code, string name)
        => Assertions.Expect(Page.GetByRole(AriaRole.Row).Filter(new() { HasText = code }).Filter(new() { HasText = name }))
            .ToBeVisibleAsync();
}
