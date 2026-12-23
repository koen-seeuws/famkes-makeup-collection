namespace FamkesMakeupCollection.Tests.Playwright.Pages;

public static class PictureLocatorExtensions
{
    /// <summary>The picture is loaded, and its first pixel has the same colour as the expected picture's.</summary>
    private const string ShowsExpectedPicture =
        """
        async (image, expectedBase64) => {
            if (!image.complete || image.naturalWidth === 0)
                return false;

            const expected = new Image();
            expected.src = `data:image/png;base64,${expectedBase64}`;
            await expected.decode();

            const colourOf = picture => {
                const context = document.createElement("canvas").getContext("2d");
                context.drawImage(picture, 0, 0);
                return context.getImageData(0, 0, 1, 1).data.join();
            };
            try {
                return colourOf(image) === colourOf(expected);
            } catch (error) {
                // It still shows a picture from another website, whose pixels can't be read.
                if (error.name === "SecurityError") return false;
                throw error;
            }
        }
        """;

    /// <summary>
    /// Waits until an <c>img</c> shows one of the <see cref="Fakes.TestPictures"/>, which it tells apart by their colour.
    /// Not for pictures on another website: browsers don't let a page read the pixels of those.
    /// </summary>
    public static async Task ExpectToShowAsync(this ILocator image, byte[] picture)
    {
        // Pictures only load once they are (almost) in view.
        await image.ScrollIntoViewIfNeededAsync();
        await image.WaitForFunctionAsync(ShowsExpectedPicture, Convert.ToBase64String(picture));
    }

    /// <summary>Waits until an <c>img</c> shows a picture from another website, and it is loaded.</summary>
    public static async Task ExpectToShowUrlAsync(this ILocator image, string url)
    {
        await Expect(image).ToHaveAttributeAsync("src", url);
        await image.ScrollIntoViewIfNeededAsync();
        await image.ExpectToBeLoadedAsync();
    }
}
