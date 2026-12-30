namespace EducationPortal.Web.AcceptanceTests;

/// <summary>
/// Opens the first screens of the scenarios once before they run. A cold Angular dev server compiles on the first visit
/// and can reload the page while it optimises its dependencies, which breaks the scenario that is filling a form.
/// </summary>
internal static class FrontendWarmUp
{
    private static readonly string[] Paths = ["/register-school", "/login"];

    public static async Task RunAsync(Uri frontend)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var page = await browser.NewPageAsync();

        // Twice: the second pass loads whatever the dev server rebuilt during the first.
        foreach (var path in Paths.Concat(Paths))
        {
            await page.GotoAsync(new Uri(frontend, path).ToString(), new() { WaitUntil = WaitUntilState.NetworkIdle, Timeout = 180_000 });
        }
    }
}
