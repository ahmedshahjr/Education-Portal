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

    /// <summary>Opens the approve-and-enrol panel, picks the child's enquiry and the first class with a free seat, and enrols.</summary>
    public async Task ApproveAndEnrolInTheFirstClass(string childName)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Approve and enrol", Exact = true }).ClickAsync();
        await Page.GetByLabel("Enquiry", new() { Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = childName }).ClickAsync();
        await Page.GetByLabel("Class", new() { Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Option).First.ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Enrol student", Exact = true }).ClickAsync();
    }

    public Task AssertEnquiryStatusShown(string status)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = status, Exact = true })).ToBeVisibleAsync();

    public Task AssertEnquiryListed(string childName)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = childName, Exact = true })).ToBeVisibleAsync();

    public Task AssertEnquiryNotListed(string childName)
        => Assertions.Expect(Page.GetByRole(AriaRole.Cell, new() { Name = childName, Exact = true })).ToHaveCountAsync(0);

    /// <summary>Opens the child's enquiry on its own page from its row in the list.</summary>
    public async Task OpenEnquiry(string childName)
        => await Page.GetByRole(AriaRole.Row).Filter(new() { HasText = childName }).GetByRole(AriaRole.Link, new() { Name = "Details" }).ClickAsync();

    public Task AssertEnquiryPageShown(string childName)
        => Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1, Name = childName })).ToBeVisibleAsync();

    public Task AssertPhoneFormatErrorShown()
        => Assertions.Expect(Page.GetByText("A phone number has 7 to 15 digits and an optional leading +.")).ToBeVisibleAsync();
}
