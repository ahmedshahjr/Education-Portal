namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's asset register, opened after the school administrator signs in (EDP-68).</summary>
public class InventoryPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/inventory";

    public async Task RegisterAsset(string serialNumber, string name, string category)
    {
        // The register form appears once the school's campus is selected, so this also waits for the page to be ready.
        await Page.GetByLabel("Serial number", new() { Exact = true }).FillAsync(serialNumber);
        await Page.GetByLabel("Item", new() { Exact = true }).FillAsync(name);
        await Page.GetByLabel("Category", new() { Exact = true }).FillAsync(category);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Register", Exact = true }).ClickAsync();
    }

    public Task AssertSerialNumberListed(string serialNumber)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = serialNumber, Exact = true })).ToBeVisibleAsync();

    public Task AssertErrorShown(string message)
        => Assertions.Expect(Page.GetByText(message, new() { Exact = true })).ToBeVisibleAsync();
}
