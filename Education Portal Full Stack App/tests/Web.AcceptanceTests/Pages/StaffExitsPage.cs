namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The staff exits screen (EDP-54): start an exit, then sign off and complete it. Needs HR &amp; Payroll on the school.</summary>
public class StaffExitsPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/exit-clearances";

    public async Task StartExit(string person, string campusName, string reason)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Start an exit", Exact = true }).ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog);
        await dialog.GetByRole(AriaRole.Combobox, new() { Name = "Campus" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = campusName, Exact = true }).ClickAsync();
        await dialog.GetByRole(AriaRole.Combobox, new() { Name = "Person" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = person, Exact = true }).ClickAsync();
        await dialog.GetByRole(AriaRole.Textbox, new() { Name = "Exit date" }).FillAsync("12/31/2026");
        await dialog.GetByRole(AriaRole.Textbox, new() { Name = "Reason" }).FillAsync(reason);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Assertions.Expect(ExitCard(person)).ToBeVisibleAsync();
    }

    public async Task SignOffNextDepartment(string person)
    {
        await ExitCard(person).GetByRole(AriaRole.Button, new() { Name = "Sign off", Exact = true }).First.ClickAsync();
        await Confirm(person, "Sign off");
    }

    public async Task CompleteExit(string person)
    {
        await ExitCard(person).GetByRole(AriaRole.Button, new() { Name = "Complete exit", Exact = true }).ClickAsync();
        await Confirm(person, "Complete exit");
    }

    public Task AssertDepartmentsCleared(string person, int count)
        => Assertions.Expect(ExitCard(person).Locator(".mm-exit__cleared")).ToHaveCountAsync(count);

    public Task AssertStatusShown(string person, string status)
        => Assertions.Expect(ExitCard(person).GetByText(status, new() { Exact = true })).ToBeVisibleAsync();

    private async Task Confirm(string person, string answer)
    {
        var question = Page.GetByRole(AriaRole.Alertdialog);
        await Assertions.Expect(question).ToContainTextAsync(person);
        await question.GetByRole(AriaRole.Button, new() { Name = answer, Exact = true }).ClickAsync();
    }

    private ILocator ExitCard(string person) => Page.Locator("mat-card.mm-exit").Filter(new() { HasText = person });
}
