namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>A brand in the table on the dashboard.</summary>
public sealed class BrandRowElement(ILocator root)
{
    public ILocator Products => root.GetByRole(AriaRole.Cell).Nth(1);
    public ILocator WishedProducts => root.GetByRole(AriaRole.Cell).Nth(2);
}
