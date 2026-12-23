namespace FamkesMakeupCollection.Tests.Playwright.Pages;

public static class PageExtensions
{
    /// <summary>Goes to an address the way a link in the app does: without asking the server for a new page.</summary>
    public static Task GoWithinAppAsync(this IPage page, string path) =>
        page.EvaluateAsync("path => Blazor.navigateTo(path)", path);
}
