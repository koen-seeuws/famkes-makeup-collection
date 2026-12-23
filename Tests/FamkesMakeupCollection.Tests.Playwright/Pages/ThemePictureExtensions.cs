namespace FamkesMakeupCollection.Tests.Playwright.Pages;

public static class ThemePictureExtensions
{
    /// <summary>The picture that decorates a place in the app, e.g. "logo" or "empty".</summary>
    public static ILocator ThemePicture(this IPage page, string slot) => page.Locator($"img[src$='theme/{slot}']:visible");

    /// <summary>Waits until an <c>img</c> shows a picture, whichever that is.</summary>
    public static async Task ExpectToBeLoadedAsync(this ILocator image)
    {
        await Expect(image).ToBeVisibleAsync();
        await image.WaitForFunctionAsync("image => image.complete && image.naturalWidth > 0");
    }
}
