namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>What only the wishlist page has; its cards are those of <see cref="AppPage"/>.</summary>
public sealed class WishlistPage(IPage page)
{
    /// <summary>The heading of a kind of items, with how many there are, e.g. "Products" and 2.</summary>
    public ILocator Group(string kind, int count) =>
        page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = $"{kind} {count}", Exact = true });
}
