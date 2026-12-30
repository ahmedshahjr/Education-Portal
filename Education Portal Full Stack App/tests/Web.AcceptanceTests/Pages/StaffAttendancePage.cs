namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The staff attendance register (HR &amp; Payroll, EDP-56): record one staff member's mark and read the register.</summary>
public class StaffAttendancePage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/staff-attendance";

    public async Task RecordMark(string person, string status, string remarks)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Record attendance", Exact = true }).ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog);
        await dialog.GetByRole(AriaRole.Combobox, new() { Name = "Staff member" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = person, Exact = true }).ClickAsync();
        await dialog.GetByRole(AriaRole.Combobox, new() { Name = "Status" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = status, Exact = true }).ClickAsync();
        await dialog.GetByRole(AriaRole.Textbox, new() { Name = "Remarks" }).FillAsync(remarks);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
    }

    public async Task AssertRegisterRow(string person, string status, string remarks)
    {
        await Assertions.Expect(Row(person).GetByText(status, new() { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(Row(person).GetByText(remarks, new() { Exact = true })).ToBeVisibleAsync();
    }

    private ILocator Row(string person) => Page.Locator("table tbody tr").Filter(new() { HasText = person });
}
