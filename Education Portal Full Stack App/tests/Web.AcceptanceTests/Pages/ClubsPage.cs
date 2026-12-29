using System.Text.RegularExpressions;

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
        await Page.Locator("form.mm-clubs__form").GetByRole(AriaRole.Combobox, new() { Name = "Campus" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = "Main campus", Exact = true }).ClickAsync();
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
            Assertions.Expect(row.GetByRole(AriaRole.Cell, new() { Name = $"{members} / 30", Exact = true })).ToBeVisibleAsync());
    }

    public Task AssertNoClubSent()
        => Assertions.Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true })).ToBeVisibleAsync();

    public async Task OpenClub(string name)
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = name, Exact = true }).ClickAsync();
        await Assertions.Expect(Page).ToHaveURLAsync(new Regex("/clubs/[0-9a-f-]{36}$"));
    }

    public async Task AssertClubPageSurvivesReload(string name)
    {
        await Page.ReloadAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Name = name, Exact = true })).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Link, new() { Name = "Back to clubs" }).ClickAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Link, new() { Name = name, Exact = true })).ToBeVisibleAsync();
    }
}
