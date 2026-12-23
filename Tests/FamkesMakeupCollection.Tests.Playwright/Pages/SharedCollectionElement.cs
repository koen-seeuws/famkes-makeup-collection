namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>What is around any page that shows which collection is open: the picker in the menu and the message above the page.</summary>
public sealed class SharedCollectionElement(IPage page)
{
    /// <summary>The name of the user's own collection in the picker.</summary>
    public const string OwnCollection = "My collection";

    private FormElement PickerForm => new(page.Locator(".collection-picker"));

    /// <summary>Only there when the user can open more than their own collection.</summary>
    public ILocator Picker => PickerForm.Field("Collection");

    /// <summary>Opens another collection: <see cref="OwnCollection"/>, or the name of somebody who shares theirs.</summary>
    public Task PickAsync(string collection) => PickerForm.ChooseAsync("Collection", collection);

    /// <summary>Tells whose collection it is, and what the user can do with it.</summary>
    public ILocator Banner => page.GetByText("This is the collection of");

    /// <summary>Shown instead of the page when the user can't open the collection.</summary>
    public ILocator NotSharedWarning => page.GetByText("This collection is not shared with you (any more).");

    public ILocator OpenOwnCollectionLink =>
        page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Open your own collection" });
}
