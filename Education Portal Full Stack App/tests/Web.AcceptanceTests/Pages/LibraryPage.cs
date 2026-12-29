namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's library, opened after the school administrator signs in (EDP-67, EDP-20).</summary>
public class LibraryPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/library";

    public async Task AddBook(string title, string author, string category, string barcodes)
    {
        // The add form appears once the school's campus is selected, so this also waits for the page to be ready.
        // The catalogue filters also have a "Category" field, so the fields are looked up in the add form.
        var button = Page.GetByRole(AriaRole.Button, new() { Name = "Add", Exact = true });
        var form = Page.Locator("form").Filter(new() { Has = button });
        await form.GetByLabel("Title", new() { Exact = true }).FillAsync(title);
        await form.GetByLabel("Author", new() { Exact = true }).FillAsync(author);
        await form.GetByLabel("Category", new() { Exact = true }).FillAsync(category);
        await form.GetByLabel("Copy barcodes, separated by commas", new() { Exact = true }).FillAsync(barcodes);
        await button.ClickAsync();
    }

    public async Task SaveLoanPeriod(int days)
    {
        await Page.GetByLabel("Loan period in days", new() { Exact = true }).FillAsync(days.ToString());
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save rules", Exact = true }).ClickAsync();
    }

    public Task AssertTitleListed(string title)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = title, Exact = true })).ToBeVisibleAsync();

    public Task AssertMessageShown(string message)
        => Assertions.Expect(Page.GetByText(message, new() { Exact = true })).ToBeVisibleAsync();
}
