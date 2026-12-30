namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's asset register, opened after the school administrator signs in (EDP-68).</summary>
public class InventoryPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/inventory";

    public async Task RegisterAsset(string serialNumber, string name, string category)
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = "Register an asset", Exact = true }).ClickAsync();
        await Page.GetByLabel("Serial number", new() { Exact = true }).FillAsync(serialNumber);
        await Page.GetByLabel("Item", new() { Exact = true }).FillAsync(name);
        await Page.GetByLabel("Category", new() { Exact = true }).FillAsync(category);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Register", Exact = true }).ClickAsync();
    }

    public Task AssertSerialNumberListed(string serialNumber)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = serialNumber, Exact = true })).ToBeVisibleAsync();

    /// <summary>Opens the asset on its own page from its row in the register.</summary>
    public Task OpenAsset(string serialNumber)
        => Page.GetByRole(AriaRole.Row).Filter(new() { HasText = serialNumber }).GetByRole(AriaRole.Link, new() { Name = "Details" }).ClickAsync();

    public Task AssertAssetPageShown(string name)
        => Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1, Name = name })).ToBeVisibleAsync();

    public Task AssertErrorShown(string message)
        => Assertions.Expect(Page.GetByText(message, new() { Exact = true })).ToBeVisibleAsync();
}
