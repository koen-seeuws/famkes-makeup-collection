using System.Net;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Theme;

/// <summary>The built-in pictures, which the app shows as long as nobody adds their own.</summary>
public sealed class ThemePicturesTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Theory]
    [InlineData("/", "empty")]
    [InlineData("/products", "empty")]
    [InlineData("/tools", "empty")]
    [InlineData("/wishlist", "wishlist")]
    [InlineData("/not-found", "not-found")]
    public async Task Page_WithoutItems_ShowsItsPictureAndTheLogo(string path, string slot)
    {
        await SignInAsync();

        await App.OpenAsync(path);

        await Page.ThemePicture(slot).ExpectToBeLoadedAsync();
        await Page.ThemePicture("logo").ExpectToBeLoadedAsync();
    }

    [Fact]
    public async Task SignInPage_ShowsTheWelcomePicture()
    {
        await new SignInPage(Page).OpenAsync();

        await Page.ThemePicture("welcome").ExpectToBeLoadedAsync();
    }

    [Theory]
    [InlineData("logo")]
    [InlineData("welcome")]
    [InlineData("empty")]
    [InlineData("wishlist")]
    [InlineData("not-found")]
    [InlineData("background")]
    public async Task Picture_WithoutOneOfOnesOwn_IsTheBuiltInDrawing(string slot)
    {
        var response = await Context.APIRequest.GetAsync($"/theme/{slot}");

        response.Status.Should().Be((int)HttpStatusCode.OK);
        response.Headers["content-type"].Should().Be("image/svg+xml");
    }

    [Theory]
    [InlineData("/theme/unknown")]
    [InlineData("/theme/logo.png")]
    [InlineData("/theme/..%2Fmakeup.db")]
    public async Task Picture_ThatIsNotOneOfTheTheme_DoesNotExist(string path)
    {
        var response = await Context.APIRequest.GetAsync(path);

        response.Status.Should().Be((int)HttpStatusCode.NotFound);
    }
}
