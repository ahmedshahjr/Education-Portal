using Microsoft.Playwright;

namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The school's class offerings, opened by the school administrator (the seats that admission approvals take).</summary>
public class ClassOfferingsPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/class-offerings";

    /// <summary>Adds a class in the selected campus with the given academic year, currency and seats. Level stays at its default.</summary>
    public async Task AddClassOffering(string academicYear, string currencyCode, int seats)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Add class offering", Exact = true }).ClickAsync();
        await Page.GetByLabel("Academic year", new() { Exact = true }).FillAsync(academicYear);
        await Page.GetByLabel("Currency", new() { Exact = true }).FillAsync(currencyCode);
        await Page.GetByLabel("Seats in total", new() { Exact = true }).FillAsync(seats.ToString());
        await Page.GetByLabel("Seats left", new() { Exact = true }).FillAsync(seats.ToString());
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
    }
}
