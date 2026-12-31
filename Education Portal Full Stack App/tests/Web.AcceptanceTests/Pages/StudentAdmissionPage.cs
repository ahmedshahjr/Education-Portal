namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's "Admit a student" form, opened after the school administrator signs in.</summary>
public class StudentAdmissionPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/student-admissions";

    public async Task AssertDocumentChoiceOffered(string documentName)
    {
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Identity document" }).ClickAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Option, new() { Name = documentName, Exact = true })).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
    }

    public async Task AssertDocumentChoiceAbsent(string documentName)
    {
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Identity document" }).ClickAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Option, new() { Name = documentName, Exact = true })).ToHaveCountAsync(0);
        await Page.Keyboard.PressAsync("Escape");
    }

    public async Task ChooseDocumentAndNumber(string documentName, string number)
    {
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Identity document" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = documentName, Exact = true }).ClickAsync();
        await Page.GetByLabel("Identity number").FillAsync(number);
        await Page.GetByLabel("Identity number").BlurAsync();
    }

    public Task AssertNumberFormatErrorShown()
        => Assertions.Expect(Page.GetByText("The number is not in the format of this document.")).ToBeVisibleAsync();

    public async Task AssertAdmitRefused()
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Admit student" }).ClickAsync();
        await Assertions.Expect(Page.GetByText("Fields that need attention")).ToBeVisibleAsync();
        await AssertNumberFormatErrorShown();
    }
}
