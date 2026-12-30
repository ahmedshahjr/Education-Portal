namespace EducationPortal.Web.AcceptanceTests.Pages;

/// <summary>Layout measurements and plain clicks that a component spec cannot check, because they need real CSS (EDP-116).</summary>
public class LayoutPage(IPage page) : BasePage(page)
{
    public override string PagePath => BaseUrl;

    public Task ResizeAsync(string size)
    {
        var parts = size.Split('x');
        return Page.SetViewportSizeAsync(int.Parse(parts[0]), int.Parse(parts[1]));
    }

    public async Task OpenAsync(string path)
    {
        await Page.GotoAsync($"{BaseUrl}{path}");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        // A redirect (sign-in, access denied) would measure the wrong page.
        new Uri(Page.Url).AbsolutePath.ShouldBe(path);
    }

    /// <summary>The shell hides horizontal overflow, so the page width alone would never show it: the content areas are measured too.</summary>
    public async Task AssertNoHorizontalOverflowAsync(string path, string size)
    {
        var overflowing = await Page.EvaluateAsync<string[]>(
            """
            () => {
              const found = [];
              if (document.documentElement.scrollWidth > window.innerWidth) {
                found.push(`document ${document.documentElement.scrollWidth}px > ${window.innerWidth}px`);
              }
              for (const selector of ['.mm-shell__content', '.mm-topbar', '.mm-shell__main']) {
                const area = document.querySelector(selector);
                if (!area) {
                  found.push(`${selector} is missing`);
                } else if (area.scrollWidth > area.clientWidth) {
                  found.push(`${selector} ${area.scrollWidth}px > ${area.clientWidth}px`);
                }
              }
              return found;
            }
            """);

        overflowing.ShouldBeEmpty($"{path} at {size}");
    }

    public async Task AssertPlainClickOpensIdentityDocumentsAsync()
    {
        // No Force: an element over the select (such as its own floating label) makes this click time out.
        await Page.Locator("app-regional-identity-fields mat-select").ClickAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Listbox)).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
    }

    public async Task AssertPlainClickOpensWholeShortcutsMenuAsync()
    {
        await Page.Locator("button[aria-label='Quick shortcuts']").ClickAsync();
        var panel = Page.Locator(".mat-mdc-menu-panel.mm-shortcuts-menu");
        await Assertions.Expect(panel).ToBeVisibleAsync();
        var clipped = await panel.EvaluateAsync<bool>(
            """
            panel => {
              const box = panel.getBoundingClientRect();
              return [...panel.querySelectorAll('.mm-apps-tile')].some(tile => {
                const rect = tile.getBoundingClientRect();
                return rect.left < box.left - 1 || rect.right > box.right + 1;
              });
            }
            """);
        clipped.ShouldBeFalse("a shortcut is cut off by the menu panel");
        await Page.Keyboard.PressAsync("Escape");
    }
}
