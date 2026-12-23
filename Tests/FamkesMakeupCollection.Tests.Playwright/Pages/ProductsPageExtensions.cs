namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>What only the products page has.</summary>
public static class ProductsPageExtensions
{
    /// <summary>Checks which products are shown, in this order.</summary>
    public static Task ExpectProductsAsync(this AppPage app, params string[] names) => Expect(app.ItemTitles).ToHaveTextAsync(names);

    public static ILocator GroupByCategorySwitch(this AppPage app) =>
        app.Toolbar.Root.GetByRole(AriaRole.Switch, new LocatorGetByRoleOptions { Name = "Group by category", Exact = true });
}
