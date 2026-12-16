namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's admission enquiries page, opened after the school administrator signs in (T-006.1).</summary>
public class AdmissionsPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/admissions";

    public async Task RecordPhoneEnquiry(string childName, string parentName, string phone)
    {
        // The button appears once the school's campus is selected, so this also waits for the page to be ready.
        await Page.GetByRole(AriaRole.Button, new() { Name = "Record enquiry", Exact = true }).ClickAsync();
        await Page.GetByLabel("Child's name").FillAsync(childName);
        await Page.GetByLabel("Parent's name").FillAsync(parentName);
        await Page.GetByLabel("Phone", new() { Exact = true }).FillAsync(phone);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Record", Exact = true }).ClickAsync();
    }

    public Task AssertEnquiryListed(string childName)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = childName, Exact = true })).ToBeVisibleAsync();

    public Task AssertEnquiryNotListed(string childName)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = childName, Exact = true })).ToHaveCountAsync(0);

    public Task AssertPhoneFormatErrorShown()
        => Assertions.Expect(Page.GetByText("A phone number has 7 to 15 digits and an optional leading +.")).ToBeVisibleAsync();
}
