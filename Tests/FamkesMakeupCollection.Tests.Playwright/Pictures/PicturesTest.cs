using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Pictures;

/// <summary>What the tests about pictures share: nearly all of them are about the pictures of one product.</summary>
public abstract class PicturesTest(TestEnvironment environment) : PlaywrightTest(environment)
{
    protected const string ProductName = "Velvet Lipstick";

    /// <summary>A picture on another website, as the app stores it: only its URL.</summary>
    protected const string WebUrl = $"https://{TestPictures.Host}/lipstick.jpg";

    protected static FilePayload GreenFile { get; } = TestPictures.File("green.png", TestPictures.Green);
    protected static FilePayload BlueFile { get; } = TestPictures.File("blue.png", TestPictures.Blue);

    /// <summary>The picture on the product's card: its thumbnail.</summary>
    protected ILocator Thumbnail => App.Item(ProductName).Picture;

    protected EnlargedPictureElement Enlarged => new(Page);

    /// <summary>Signs in with an account that has one product, with these pictures.</summary>
    protected async Task<TestUser> SignInWithProductAsync(string? webUrl = null, params IEnumerable<byte[]> pictures)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product(ProductName) with { ThumbnailUrl = webUrl }, pictures);
        return user;
    }

    protected async Task<DialogElement> OpenDetailsAsync()
    {
        await App.OpenAsync("/products");
        return await App.OpenDetailsAsync(ProductName);
    }

    protected async Task<DialogElement> OpenFormAsync()
    {
        var details = await OpenDetailsAsync();
        await details.EditAsync();
        return details;
    }
}
