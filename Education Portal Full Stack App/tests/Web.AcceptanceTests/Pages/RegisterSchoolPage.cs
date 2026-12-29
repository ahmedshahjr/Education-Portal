namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>The public self-service registration form on the master address (ADR-020).</summary>
public class RegisterSchoolPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/register-school";

    public async Task RegisterAsync(string schoolName, string countryName, string email, string password)
    {
        await GotoAsync();
        await Page.GetByLabel("School name").FillAsync(schoolName);
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Choose your country" }).ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = countryName, Exact = true }).ClickAsync();
        await Page.GetByLabel("Your email").FillAsync(email);
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
        await Page.GetByLabel("Retype password").FillAsync(password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Create school" }).ClickAsync();
        await Assertions.Expect(Page.GetByText("Your school is ready. Sign in with your email and password.")).ToBeVisibleAsync();
    }
}
