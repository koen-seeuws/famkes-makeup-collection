namespace FamkesMakeupCollection.Tests.Playwright.Pages;

public static class PageExtensions
{
    /// <summary>Goes to an address the way a link in the app does: without asking the server for a new page.</summary>
    public static Task GoWithinAppAsync(this IPage page, string path) =>
        page.EvaluateAsync("path => Blazor.navigateTo(path)", path);

    /// <summary>Keeps whatever the app deletes from now on waiting, until the result is set.</summary>
    public static async Task<TaskCompletionSource> HoldDeletingAsync(this IPage page)
    {
        var goOn = new TaskCompletionSource();
        await page.RouteAsync("**/api/**", async route =>
        {
            if (route.Request.Method == "DELETE")
                await goOn.Task;
            await route.ContinueAsync();
        });
        return goOn;
    }
}
