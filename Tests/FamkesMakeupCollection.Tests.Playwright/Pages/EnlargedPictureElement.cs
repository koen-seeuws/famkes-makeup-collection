namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The dialog that shows an item's pictures as large as the screen allows.</summary>
public sealed class EnlargedPictureElement(IPage page)
{
    /// <summary>Has the item's name as title, like the details it is opened from.</summary>
    public ILocator Root => page.GetByRole(AriaRole.Dialog).Filter(new LocatorFilterOptions { Has = page.Locator(".picture-dialog") });

    /// <summary>Only when the item has several pictures.</summary>
    public PictureCarouselElement Carousel => new(Root);

    /// <summary>The picture, when it is the item's only one.</summary>
    public ILocator Image => Root.Locator("img");
}
