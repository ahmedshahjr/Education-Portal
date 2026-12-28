namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's clubs screen (EDP-62, on the Club model of EDP-64), opened after the school administrator signs in.</summary>
public class ClubsPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/clubs";

    public async Task AddClub(string name, string description)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Add club", Exact = true }).ClickAsync();
        await Page.GetByLabel("Club name", new() { Exact = true }).FillAsync(name);
        await Page.GetByLabel("Description", new() { Exact = true }).FillAsync(description);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
    }

    public async Task TryToAddClub(string name)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Add club", Exact = true }).ClickAsync();
        await Page.GetByLabel("Club name", new() { Exact = true }).FillAsync(name);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
    }

    public Task AssertClubListed(string name, string campus, int members)
    {
        var row = Page.GetByRole(AriaRole.Row).Filter(new() { HasText = name });
        return Task.WhenAll(
            Assertions.Expect(row.GetByRole(AriaRole.Cell, new() { Name = name, Exact = true })).ToBeVisibleAsync(),
            Assertions.Expect(row.GetByRole(AriaRole.Cell, new() { Name = campus, Exact = true })).ToBeVisibleAsync(),
            Assertions.Expect(row.GetByRole(AriaRole.Cell, new() { Name = members.ToString(), Exact = true })).ToBeVisibleAsync());
    }

    public Task AssertNoClubSent()
        => Assertions.Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })).ToBeVisibleAsync();
}
