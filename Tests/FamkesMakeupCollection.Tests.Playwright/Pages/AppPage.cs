namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>What a user sees on any page of the app: the menu, the items of a collection, messages and dialogs.</summary>
public sealed class AppPage(IPage page)
{
    /// <summary>The name of the page that is open.</summary>
    public ILocator Heading => page.Locator("h1");

    public ILocator Menu => page.GetByRole(AriaRole.Navigation);

    /// <summary>The search field, filters and buttons above the items of a collection.</summary>
    public FormElement Toolbar => new(page.Locator(".item-toolbar"));

    public ILocator SearchField => Toolbar.Root.GetByPlaceholder("Search");

    /// <summary>Keeps the toolbar on the screen while the page scrolls, or lets it scroll along again.</summary>
    public ILocator PinButton => Toolbar.Button("Keep the filters on the screen");

    /// <summary>How many filters are on, at the corner of the icon that opens them. Only there while one is.</summary>
    public ILocator FilterCount => Toolbar.Root.Locator(".item-toolbar-count");

    /// <summary>What the page says when there is nothing to show, with a button to do something about it.</summary>
    public FormElement EmptyState => new(page.Locator(".empty-state"));

    /// <summary>The names of all items on the page, in order.</summary>
    public ILocator ItemTitles => page.Locator(".item-card-title");

    /// <summary>The categories the products are grouped by, with how many there are, e.g. "Lips 2".</summary>
    public ILocator GroupTitles => page.Locator(".item-group-title");

    /// <summary>Opens a page, e.g. "/products", and waits until the app has started.</summary>
    public async Task OpenAsync(string path)
    {
        await page.GotoAsync(path);
        await Expect(Heading).ToBeVisibleAsync();
    }

    public ILocator Button(string name) => page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = name, Exact = true });

    public ItemCardElement Item(string title) => new(page.Locator(".item-card").Filter(new LocatorFilterOptions
    {
        Has = page.Locator(".item-card-title").GetByText(title, new LocatorGetByTextOptions { Exact = true })
    }));

    /// <summary>The dialog with this title, e.g. "Add product".</summary>
    public DialogElement Dialog(string title) =>
        new(page.GetByRole(AriaRole.Dialog, new PageGetByRoleOptions { Name = title, Exact = true }));

    /// <summary>Opens a page and presses a button like "Add product", which is also the title of the form it opens.</summary>
    public async Task<DialogElement> OpenAddFormAsync(string path, string button)
    {
        await OpenAsync(path);
        await Button(button).ClickAsync();
        return Dialog(button);
    }

    /// <summary>Opens the form to add a copy of an item on the page.</summary>
    /// <param name="kind">What the item is, e.g. "product".</param>
    public async Task<DialogElement> OpenDuplicateFormAsync(string itemTitle, string kind)
    {
        var details = await OpenDetailsAsync(itemTitle);
        await details.ConfirmAsync("Duplicate");
        return Dialog($"Duplicate {kind}");
    }

    /// <summary>Opens the read-only details of an item on the page.</summary>
    public async Task<DialogElement> OpenDetailsAsync(string itemTitle)
    {
        await Item(itemTitle).OpenButton.ClickAsync();
        return Dialog(itemTitle);
    }

    /// <summary>Opens the form to change an item on the page. It keeps the title of the details.</summary>
    public async Task<DialogElement> OpenEditFormAsync(string itemTitle)
    {
        var dialog = await OpenDetailsAsync(itemTitle);
        await dialog.EditAsync();
        return dialog;
    }

    /// <summary>Opens an item on the page, and presses Delete there.</summary>
    /// <returns>The question whether to delete it.</returns>
    public async Task<DialogElement> AskToDeleteAsync(string itemTitle)
    {
        var dialog = await OpenDetailsAsync(itemTitle);
        await dialog.Button("Delete").ClickAsync();
        return Dialog("Delete");
    }

    /// <summary>Puts the items in an order from the list "Sort by".</summary>
    public Task SortByAsync(string order) => Toolbar.ChooseAsync("Sort by", order);

    /// <summary>Checks that a message pops up, e.g. "'Velvet Lipstick' added.".</summary>
    public Task ExpectMessageAsync(string text) =>
        Expect(page.Locator(".mud-snackbar").Filter(new LocatorFilterOptions { HasText = text })).ToBeVisibleAsync();
}
