namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page where users manage the colour families of their products.</summary>
public sealed class ColourFamiliesPage(IPage page)
{
    /// <summary>The form to add a colour family.</summary>
    public FormElement AddForm => new(page.Locator("#add-colour-family"));

    /// <summary>The colour families the user has.</summary>
    public FormElement ColourFamilies => new(page.Locator("#colour-families"));

    /// <summary>The names of the colour families, in order.</summary>
    public ILocator Names => ColourFamilies.Root.Locator(".choice-name");

    /// <summary>One of the common colour families that can be added with one click.</summary>
    public ILocator Suggestion(string name) =>
        AddForm.Root.GetByRole(AriaRole.Group, new LocatorGetByRoleOptions { Name = "Common colour families" })
            .GetByText(name, new LocatorGetByTextOptions { Exact = true });
}
