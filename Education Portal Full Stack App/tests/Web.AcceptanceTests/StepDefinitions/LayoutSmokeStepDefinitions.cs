namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

/// <summary>Lightweight layout checks on key pages (EDP-116). The school and sign-in steps are the admission scenarios'.</summary>
[Binding]
public sealed class LayoutSmokeStepDefinitions(LayoutPage layoutPage)
{
    [Then("these pages have no horizontal overflow at {string} and {string}")]
    public async Task ThenThesePagesHaveNoHorizontalOverflow(string phone, string desktop, DataTable pages)
    {
        foreach (var size in new[] { phone, desktop })
        {
            await layoutPage.ResizeAsync(size);
            foreach (var row in pages.Rows)
            {
                await layoutPage.OpenAsync(row["path"]);
                await layoutPage.AssertNoHorizontalOverflowAsync(row["path"], size);
            }
        }
    }

    [Then("a plain click opens the identity document list at {string} and {string}")]
    public async Task ThenAPlainClickOpensTheIdentityDocumentList(string phone, string desktop)
    {
        foreach (var size in new[] { phone, desktop })
        {
            await layoutPage.ResizeAsync(size);
            await layoutPage.OpenAsync("/people/new");
            await layoutPage.AssertPlainClickOpensIdentityDocumentsAsync();
        }
    }

    [Then("a plain click opens the whole shortcuts menu at {string}")]
    public async Task ThenAPlainClickOpensTheWholeShortcutsMenu(string desktop)
    {
        await layoutPage.ResizeAsync(desktop);
        await layoutPage.OpenAsync("/");
        await layoutPage.AssertPlainClickOpensWholeShortcutsMenuAsync();
    }
}
