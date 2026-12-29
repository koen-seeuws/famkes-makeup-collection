using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Pictures;

/// <summary>A copy of an item gets its own copies of the owner's pictures.</summary>
public sealed class DuplicatePicturesTests(TestEnvironment environment) : PicturesTest(environment)
{
    private const string Copy = "Velvet Lipstick Mini";

    [Fact]
    public async Task Duplicate_CopiesThePictures_WhichStayWhenTheOriginalIsDeleted()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product(ProductName) with { ThumbnailUrl = WebUrl, ThumbnailPictureIndex = 1 }, TestPictures.Green, TestPictures.Blue);
        var form = await OpenDuplicateFormAsync();
        var pictures = new ItemPicturesElement(form);
        await Expect(pictures.All).ToHaveCountAsync(3);
        await pictures.Image(PictureNames.Web).ExpectToShowUrlAsync(WebUrl);
        await pictures.Image(PictureNames.First).ExpectToShowAsync(TestPictures.Green);
        await pictures.Image(PictureNames.Second).ExpectToShowAsync(TestPictures.Blue);
        await pictures.ExpectThumbnailAsync(PictureNames.Second);
        await form.SaveAsync();
        await App.ExpectMessageAsync($"'{Copy}' added.");

        await user.DeleteProductAsync(ProductName);
        await App.OpenAsync("/products");

        await App.Item(Copy).Picture.ExpectToShowAsync(TestPictures.Blue);
        pictures = new ItemPicturesElement(await App.OpenDetailsAsync(Copy));
        await Expect(pictures.All).ToHaveCountAsync(3);
        await pictures.Image(PictureNames.First).ExpectToShowAsync(TestPictures.Green);
        await pictures.Image(PictureNames.Second).ExpectToShowAsync(TestPictures.Blue);
    }

    [Fact]
    public async Task Duplicate_ATool_CopiesItsPicture()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush"), TestPictures.Green);
        await App.OpenAsync("/tools");

        var form = await App.OpenDuplicateFormAsync("Fan Brush", "tool");
        await form.FillAsync("Name", "Travel Brush");
        await form.SaveAsync();

        await App.Item("Travel Brush").Picture.ExpectToShowAsync(TestPictures.Green);
    }

    [Fact]
    public async Task CopiedPictures_CanBeChangedInTheForm_WithoutChangingTheOriginal()
    {
        var user = await SignInWithProductAsync(pictures: [TestPictures.Green, TestPictures.Blue]);
        var original = await user.GetProductAsync(ProductName);
        var form = await OpenDuplicateFormAsync();
        var pictures = new ItemPicturesElement(form);

        await pictures.DeleteAsync(PictureNames.First);
        await pictures.AddAsync(GreenFile);
        await Expect(pictures.All).ToHaveCountAsync(2);
        await pictures.EnlargeButton(PictureNames.First).ClickAsync();
        await Enlarged.Carousel.ImageInView.ExpectToShowAsync(TestPictures.Blue);
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Enlarged.Root).ToBeHiddenAsync();
        await pictures.Image(PictureNames.First).ExpectToShowAsync(TestPictures.Blue);
        await form.SaveAsync();

        await App.Item(Copy).Picture.ExpectToShowAsync(TestPictures.Blue);
        (await user.GetProductAsync(Copy)).PictureKeys.Should().HaveCount(2).And.NotIntersectWith(original.PictureKeys);
        (await user.GetProductAsync(ProductName)).Should().BeEquivalentTo(original);
    }

    [Fact]
    public async Task Duplicate_WithAPictureThatCanNotBeDownloaded_CopiesTheOthersAndSaysSo()
    {
        var user = await SignInWithProductAsync(pictures: [TestPictures.Green, TestPictures.Blue]);
        var original = await user.GetProductAsync(ProductName);
        await Page.RouteAsync($"**/api/pictures/**/{original.PictureKeys[0]}", route => route.AbortAsync());

        var form = await OpenDuplicateFormAsync();

        await App.ExpectMessageAsync("1 picture could not be copied. Everything else is filled in.");
        var pictures = new ItemPicturesElement(form);
        await Expect(pictures.All).ToHaveCountAsync(1);
        await pictures.Image(PictureNames.First).ExpectToShowAsync(TestPictures.Blue);
        await form.SaveAsync();
        await App.Item(Copy).Picture.ExpectToShowAsync(TestPictures.Blue);
    }

    [Fact]
    public async Task Duplicate_WhileThePicturesDownload_CanNotBePressedAgain()
    {
        await SignInWithProductAsync(pictures: TestPictures.Green);
        var details = await OpenDetailsAsync();
        var download = await HoldDownloadsAsync();

        await details.Button("Duplicate").ClickAsync();
        await Expect(details.Button("Duplicate")).ToBeDisabledAsync();
        await Expect(details.Button("Duplicate")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        download.SetResult();

        await Expect(App.Dialog("Duplicate product").Root).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task Duplicate_ClosingTheDetailsWhileThePicturesDownload_StopsIt()
    {
        await SignInWithProductAsync(pictures: TestPictures.Green);
        var details = await OpenDetailsAsync();
        var download = await HoldDownloadsAsync();

        await details.Button("Duplicate").ClickAsync();
        await Expect(details.Button("Duplicate")).ToBeDisabledAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(details.Root).ToBeHiddenAsync();
        download.SetResult();

        // If the form of the copy opened after all, there would be two dialogs.
        await App.Button("Add product").ClickAsync();
        await Expect(App.Dialog("Add product").Root).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task Duplicate_EnlargingAPictureWhileThePicturesDownload_StopsIt()
    {
        await SignInWithProductAsync(pictures: TestPictures.Green);
        var details = await OpenDetailsAsync();
        var download = await HoldDownloadsAsync();

        await details.Button("Duplicate").ClickAsync();
        await new ItemPicturesElement(details).EnlargeButton(PictureNames.First).ClickAsync();
        await Expect(Enlarged.Root).ToBeVisibleAsync();
        await Expect(details.Button("Duplicate")).ToBeEnabledAsync();
        download.SetResult();

        await Page.Keyboard.PressAsync("Escape");
        await Expect(Enlarged.Root).ToBeHiddenAsync();
        await details.ConfirmAsync("Duplicate");
        await Expect(App.Dialog("Duplicate product").Root).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(1);
    }

    /// <summary>Opens the form of a copy of the product, and gives the copy a name of its own.</summary>
    private async Task<DialogElement> OpenDuplicateFormAsync()
    {
        await App.OpenAsync("/products");
        var form = await App.OpenDuplicateFormAsync(ProductName, "product");
        await form.FillAsync("Name", Copy);
        return form;
    }

    /// <summary>Keeps pictures from being downloaded from now on, until the result is set.</summary>
    private async Task<TaskCompletionSource> HoldDownloadsAsync()
    {
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/api/pictures/**", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        return release;
    }
}
