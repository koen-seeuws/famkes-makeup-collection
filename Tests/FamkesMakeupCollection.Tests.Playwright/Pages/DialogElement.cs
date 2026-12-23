namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>A dialog: the details or the form of an item, or a question.</summary>
public sealed class DialogElement(ILocator root) : FormElement(root)
{
    /// <summary>Whether the item in the details is owned or on the wishlist.</summary>
    public ILocator Status => Root.Locator(".status-chip");

    /// <summary>The value next to a label in the read-only details of an item.</summary>
    public ILocator Detail(string label) => Root.Locator(".detail-field").Filter(new LocatorFilterOptions
    {
        Has = Root.Page.Locator(".detail-label").GetByText(label, new LocatorGetByTextOptions { Exact = true })
    }).Locator(".detail-value");

    /// <summary>Clicks next to the dialog, on what is behind it.</summary>
    public Task ClickNextToItAsync() => Root.Page.Mouse.ClickAsync(5, 5);

    /// <summary>Goes from the details to the form.</summary>
    public Task EditAsync() => Button("Edit").ClickAsync();

    /// <summary>Saves the form, and waits until the dialog closed.</summary>
    public Task SaveAsync() => ConfirmAsync("Save");

    /// <summary>Answers a question, e.g. with "Delete", and waits until the dialog closed.</summary>
    public async Task ConfirmAsync(string button)
    {
        await Button(button).ClickAsync();
        await Expect(Root).ToBeHiddenAsync();
    }
}
