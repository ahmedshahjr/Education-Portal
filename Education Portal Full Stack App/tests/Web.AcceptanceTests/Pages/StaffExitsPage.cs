namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The staff exits screen (EDP-54): start an exit, then sign off and complete it. Needs HR &amp; Payroll on the school.</summary>
public class StaffExitsPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/exit-clearances";

    public async Task StartExit(string person, string campusName, string reason)
    {
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Campus", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = campusName, Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Person", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = person, Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Reason", Exact = true }).FillAsync(reason);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Start exit", Exact = true }).ClickAsync();
        await Assertions.Expect(ExitCard(person)).ToBeVisibleAsync();
    }

    public async Task SignOffNextDepartment(string person)
        => await ExitCard(person).GetByRole(AriaRole.Button, new() { Name = "Sign off", Exact = true }).First.ClickAsync();

    public async Task CompleteExit(string person)
        => await ExitCard(person).GetByRole(AriaRole.Button, new() { Name = "Complete exit", Exact = true }).ClickAsync();

    public Task AssertDepartmentsCleared(string person, int count)
        => Assertions.Expect(ExitCard(person).Locator(".mm-exit__cleared")).ToHaveCountAsync(count);

    public Task AssertStatusShown(string person, string status)
        => Assertions.Expect(ExitCard(person).GetByText(status, new() { Exact = true })).ToBeVisibleAsync();

    private ILocator ExitCard(string person) => Page.Locator("mat-card.mm-exit").Filter(new() { HasText = person });
}
