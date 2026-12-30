namespace EducationPortal.Web.AcceptanceTests.Pages;

public abstract class BasePage(IPage page)
{
    protected static string BaseUrl => AspireSetup.App.GetEndpoint(Services.WebFrontend).ToString().TrimEnd('/');

    public abstract string PagePath { get; }

    protected IPage Page { get; } = page;

    // The first page load waits for the Angular dev server to compile, which takes longer on a cold CI runner.
    public Task GotoAsync() => Page.GotoAsync(PagePath, new() { Timeout = 180_000 });
}
