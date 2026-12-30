namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The "add a person" page of the school's people (staff, principals and teachers).</summary>
public class PersonPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/people/new";

    public async Task AssertDocumentChoiceOffered(string documentName)
    {
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Identity document" }).ClickAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Option, new() { Name = documentName, Exact = true })).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
    }

    public async Task EnterDocumentAndNumber(string documentName, string number)
    {
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Identity document" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = documentName, Exact = true }).ClickAsync();
        await Page.GetByLabel("Identity number").FillAsync(number);
        await Page.GetByLabel("Identity number").BlurAsync();
    }

    public Task AssertNumberFormatErrorShown()
        => Assertions.Expect(Page.GetByText("The number is not in the format of this document.")).ToBeVisibleAsync();
}
