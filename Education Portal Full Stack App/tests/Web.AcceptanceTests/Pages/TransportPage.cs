using System.Globalization;

namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The transport screen and the page that adds or edits a vehicle with its driver and conductor (EDP-71).</summary>
public class TransportPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/transport";

    public async Task AddVehicle(string plate, int seats)
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = "Add vehicle", Exact = true }).ClickAsync();
        await Page.GetByLabel("Plate number").FillAsync(plate);
        await FillSeats(seats);
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Fitness expiry" }).FillAsync("6/1/2027");
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Insurance expiry" }).FillAsync("6/1/2027");
        await Save();
    }

    public async Task ChangeSeats(string plate, int seats)
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = $"Edit {plate}", Exact = true }).ClickAsync();
        await Assertions.Expect(Page.GetByLabel("Plate number")).ToHaveValueAsync(plate);
        await FillSeats(seats);
        await Save();
    }

    public async Task DeleteVehicle(string plate)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = $"Delete {plate}", Exact = true }).ClickAsync();
        var question = Page.GetByRole(AriaRole.Alertdialog);
        await Assertions.Expect(question).ToContainTextAsync(plate);
        await question.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
    }

    public async Task TypeAndCancel(string plate)
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = "Add vehicle", Exact = true }).ClickAsync();
        await Page.GetByLabel("Plate number").FillAsync(plate);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).ClickAsync();
    }

    public Task AssertAsksToLeave()
        => Assertions.Expect(Page.GetByRole(AriaRole.Alertdialog)).ToContainTextAsync("Leave without saving?");

    public Task AssertVehicleListed(string plate, string seats)
        => Assertions.Expect(Row(plate).GetByRole(AriaRole.Cell, new() { Name = seats, Exact = true })).ToBeVisibleAsync();

    public Task AssertVehicleNotListed(string plate)
        => Assertions.Expect(Row(plate)).ToHaveCountAsync(0);

    private Task FillSeats(int seats)
        => Page.GetByLabel("Seat capacity").FillAsync(seats.ToString(CultureInfo.InvariantCulture));

    private Task Save()
        => Page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();

    private ILocator Row(string plate) => Page.GetByRole(AriaRole.Row).Filter(new() { HasText = plate });
}
