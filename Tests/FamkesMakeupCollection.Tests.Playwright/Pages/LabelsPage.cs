namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page where users manage the labels for their products.</summary>
public sealed class LabelsPage(IPage page)
{
    /// <summary>The form to add a label.</summary>
    public FormElement AddForm => new(page.Locator("#add-label"));

    /// <summary>The labels the user has.</summary>
    public FormElement Labels => new(page.Locator("#labels"));

    /// <summary>The names of the labels, in order.</summary>
    public ILocator Names => Labels.Root.Locator(".choice-name");

    /// <summary>One of the common labels that can be added with one click.</summary>
    public ILocator Suggestion(string name) => AddForm.Root.GetByRole(AriaRole.Group, new LocatorGetByRoleOptions { Name = "Common labels" })
        .GetByText(name, new LocatorGetByTextOptions { Exact = true });

    /// <summary>The row of a label, with how many products have it.</summary>
    public ILocator Row(string name) => Labels.Root.GetByRole(AriaRole.Listitem).Filter(new LocatorFilterOptions
    {
        Has = page.Locator(".choice-name").GetByText(name, new LocatorGetByTextOptions { Exact = true })
    });

    public async Task AddAsync(string name)
    {
        await AddForm.Field("Name").FillAsync(name);
        await AddForm.Button("Add label").ClickAsync();
    }
}
