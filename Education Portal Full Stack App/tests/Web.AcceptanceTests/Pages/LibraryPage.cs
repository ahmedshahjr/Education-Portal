namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's library, opened after the school administrator signs in (EDP-67, EDP-20).</summary>
public class LibraryPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/library";

    public async Task AddBook(string title, string author, string category, string barcodes)
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = "Add a title", Exact = true }).ClickAsync();
        await Page.GetByLabel("Title", new() { Exact = true }).FillAsync(title);
        await Page.GetByLabel("Author", new() { Exact = true }).FillAsync(author);
        await Page.GetByLabel("Category", new() { Exact = true }).FillAsync(category);
        await Page.GetByLabel("Copy barcodes, separated by commas", new() { Exact = true }).FillAsync(barcodes);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
    }

    public async Task SaveLoanPeriod(int days)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Circulation rules", Exact = true }).ClickAsync();
        await Page.GetByLabel("Loan period in days", new() { Exact = true }).FillAsync(days.ToString());
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save rules", Exact = true }).ClickAsync();
    }

    public Task AssertTitleListed(string title)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = title, Exact = true })).ToBeVisibleAsync();

    public Task AssertMessageShown(string message)
        => Assertions.Expect(Page.GetByText(message, new() { Exact = true })).ToBeVisibleAsync();
}
