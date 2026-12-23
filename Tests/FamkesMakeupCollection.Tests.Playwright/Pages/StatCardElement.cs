namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>A figure at the top of the dashboard.</summary>
public sealed class StatCardElement(ILocator root)
{
    public ILocator Root => root;
    public ILocator Value => root.Locator(".stat-value");

    /// <summary>The small text below the figure, e.g. "of 2 brands".</summary>
    public ILocator Detail => root.Locator(".stat-detail");
}
