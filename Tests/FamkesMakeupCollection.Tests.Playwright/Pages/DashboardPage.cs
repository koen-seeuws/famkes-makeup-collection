namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The figures about a collection.</summary>
public sealed class DashboardPage(IPage page)
{
    /// <summary>The products that are past their best, or almost.</summary>
    public ILocator UseSoon => page.Locator("#use-soon");

    /// <summary>The names of the products to use first, in order.</summary>
    public ILocator UseSoonNames => UseSoon.GetByRole(AriaRole.Link);

    public ILocator UsageStatus => page.Locator("#usage-status");

    public ILocator Categories => page.Locator("#categories");

    public FormElement Brands => new(page.Locator("#brands"));

    /// <summary>The names in the table of brands, in order.</summary>
    public ILocator BrandNames => BrandRows.Locator("td:first-child");

    private ILocator BrandRows => Brands.Root.Locator("tbody tr");

    /// <summary>One of the cards at the top, e.g. "Total spent".</summary>
    public StatCardElement Stat(string label) => new(page.Locator(".stat-card").Filter(new LocatorFilterOptions
    {
        Has = page.Locator(".stat-label").GetByText(label, new LocatorGetByTextOptions { Exact = true })
    }));

    public BrandRowElement Brand(string name) => new(BrandRows.Filter(new LocatorFilterOptions
    {
        Has = page.GetByRole(AriaRole.Cell, new PageGetByRoleOptions { Name = name, Exact = true })
    }));

    /// <summary>What is next to a product to use first: the day it is best used by.</summary>
    public ILocator UseSoonDate(string product) => UseSoon.Locator(".use-soon-row").Filter(new LocatorFilterOptions
    {
        Has = page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = product, Exact = true })
    }).Locator(".use-soon-date");

    /// <summary>The rows of a panel that divides the products, e.g. one row per category.</summary>
    /// <param name="panel"><see cref="UsageStatus"/> or <see cref="Categories"/>.</param>
    public static ILocator Breakdown(ILocator panel) => panel.Locator(".breakdown-item");

    /// <summary>Goes to the products that a panel tells about, e.g. "Lips" or "In use".</summary>
    public static Task OpenProductsAsync(ILocator panel, string name) =>
        panel.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = name, Exact = true }).ClickAsync();
}
