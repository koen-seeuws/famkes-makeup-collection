namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The card of a product or tool.</summary>
public sealed class ItemCardElement(ILocator root)
{
    public ILocator Root => root;

    /// <summary>Everything the card offers to do.</summary>
    public ILocator Buttons => root.GetByRole(AriaRole.Button);

    /// <summary>What is below the name, e.g. a product's brand and shade.</summary>
    public ILocator Subtitle => root.Locator(".item-card-subtitle");

    public ILocator Price => root.Locator(".item-card-price");

    /// <summary>Small labels, e.g. what it is and the usage status.</summary>
    public ILocator Tags => root.Locator(".item-tag");

    public ILocator WishlistBadge => root.Locator(".item-card-badge").GetByText("Wishlist");

    /// <summary>How many there are, only shown for more than one.</summary>
    public ILocator Quantity => root.Locator(".item-tag.quantity");

    public ILocator NotesIcon => root.Locator(".item-card-notes");

    /// <summary>Only when there is a picture; otherwise an icon is shown.</summary>
    public ILocator Picture => root.Locator(".item-card-media img");

    /// <summary>The name, which opens the details.</summary>
    public ILocator OpenButton => root.Locator(".item-card-title");

    /// <summary>Moves an item from the wishlist to the collection.</summary>
    public ILocator GotItButton => Button("Got it");

    /// <summary>Checks that the whole card is in view, halfway between the top and the bottom of the screen.</summary>
    public async Task ExpectInTheMiddleAsync()
    {
        await root.WaitForFunctionAsync(
            """
            card => {
                const { top, bottom } = card.getBoundingClientRect();
                return Math.abs((top + bottom) / 2 - window.innerHeight / 2) < 5;
            }
            """);
        await Expect(root).ToBeInViewportAsync(new() { Ratio = 1 });
    }

    /// <summary>Checks that the card starts below a bar at the top of the screen, close to it.</summary>
    public async Task ExpectRightBelowAsync(ILocator bar) =>
        await root.WaitForFunctionAsync(
            """
            (card, bar) => {
                const space = card.getBoundingClientRect().top - bar.getBoundingClientRect().bottom;
                return space >= 0 && space < 30;
            }
            """,
            await bar.ElementHandleAsync());

    private ILocator Button(string name) => root.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name, Exact = true });
}
