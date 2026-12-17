namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's student directory, opened after the school administrator signs in (EDP-30).</summary>
public class StudentDirectoryPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/students";

    public Task AssertStudentListed(string fullName)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = fullName, Exact = true })).ToBeVisibleAsync();
}
