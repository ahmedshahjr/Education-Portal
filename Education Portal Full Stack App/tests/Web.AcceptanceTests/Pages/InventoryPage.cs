namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's asset register, opened after the school administrator signs in (EDP-68).</summary>
public class InventoryPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/inventory";

    public async Task RegisterAsset(string serialNumber, string name, string category)
    {
        // The register form appears once the school's campus is selected, so this also waits for the page to be ready.
        // The register filters also have a "Category" field, so the fields are looked up in the register form.
        var button = Page.GetByRole(AriaRole.Button, new() { Name = "Register", Exact = true });
        var form = Page.Locator("form").Filter(new() { Has = button });
        var serial = form.GetByLabel("Serial number", new() { Exact = true });
        // A successful registration clears the form when the server answers, which would wipe fields typed too early.
        await Assertions.Expect(serial).ToHaveValueAsync(string.Empty);
        await serial.FillAsync(serialNumber);
        await form.GetByLabel("Item", new() { Exact = true }).FillAsync(name);
        await form.GetByLabel("Category", new() { Exact = true }).FillAsync(category);
        await button.ClickAsync();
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
