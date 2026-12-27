namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page where users manage the finishes of their products.</summary>
public sealed class FinishesPage(IPage page)
{
    /// <summary>The form to add a finish.</summary>
    public FormElement AddForm => new(page.Locator("#add-finish"));

    /// <summary>The finishes the user has.</summary>
    public FormElement Finishes => new(page.Locator("#finishes"));

    /// <summary>The names of the finishes, in order.</summary>
    public ILocator Names => Finishes.Root.Locator(".choice-name");

    /// <summary>One of the common finishes that can be added with one click.</summary>
    public ILocator Suggestion(string name) => AddForm.Root.GetByRole(AriaRole.Group, new LocatorGetByRoleOptions { Name = "Common finishes" })
        .GetByText(name, new LocatorGetByTextOptions { Exact = true });
}
