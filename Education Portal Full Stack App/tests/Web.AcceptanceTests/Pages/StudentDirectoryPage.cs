using System.Text.RegularExpressions;

namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's student directory, opened after the school administrator signs in (EDP-30).</summary>
public class StudentDirectoryPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/students";

    public Task AssertStudentListed(string fullName)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = fullName, Exact = true })).ToBeVisibleAsync();

    public async Task OpenStudent(string fullName)
    {
        await Page.GetByRole(AriaRole.Cell, new() { Name = fullName, Exact = true }).ClickAsync();
        await Assertions.Expect(Page).ToHaveURLAsync(new Regex("/students/[0-9a-f-]{36}$"));
    }

    public async Task AssertStudentPageSurvivesReload(string fullName)
    {
        await Page.ReloadAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Name = fullName, Exact = true })).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Link, new() { Name = "Back to students" }).ClickAsync();
        await AssertStudentListed(fullName);
    }
}
