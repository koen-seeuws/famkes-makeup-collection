using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Pictures;

public sealed class ThumbnailTests(TestEnvironment environment) : PicturesTest(environment)
{
    [Fact]
    public async Task ChooseThumbnail_AnotherPicture_ShowsItOnTheCard()
    {
        var user = await SignInWithProductAsync(pictures: [TestPictures.Green, TestPictures.Blue]);
        var form = await OpenFormAsync();
        await Thumbnail.ExpectToShowAsync(TestPictures.Green);
        var pictures = new ItemPicturesElement(form);
        await pictures.ExpectThumbnailAsync(PictureNames.First);

        await pictures.ThumbnailButton(PictureNames.Second).ClickAsync();
        await pictures.ExpectThumbnailAsync(PictureNames.Second);
        await form.SaveAsync();

        await Thumbnail.ExpectToShowAsync(TestPictures.Blue);
        var product = await user.GetProductAsync(ProductName);
        product.ThumbnailPictureKey.Should().Be(product.PictureKeys[1]);
    }

    [Fact]
    public async Task ChooseThumbnail_ANewPicture_ShowsItOnTheCard()
    {
        await SignInWithProductAsync(pictures: TestPictures.Green);
        var form = await OpenFormAsync();
        var pictures = new ItemPicturesElement(form);

        await pictures.AddAsync(BlueFile);
        await pictures.ThumbnailButton(PictureNames.Second).ClickAsync();
        await form.SaveAsync();

        await Thumbnail.ExpectToShowAsync(TestPictures.Blue);
    }

    [Fact]
    public async Task ChooseThumbnail_Cancelled_KeepsTheOldOne()
    {
        var user = await SignInWithProductAsync(pictures: [TestPictures.Green, TestPictures.Blue]);
        var form = await OpenFormAsync();
        var pictures = new ItemPicturesElement(form);

        await pictures.ThumbnailButton(PictureNames.Second).ClickAsync();
        await pictures.ExpectThumbnailAsync(PictureNames.Second);
        await form.ConfirmAsync("Cancel");

        await Thumbnail.ExpectToShowAsync(TestPictures.Green);
        (await user.GetProductAsync(ProductName)).ThumbnailPictureKey.Should().BeNull();
    }

    [Fact]
    public async Task WebPicture_StaysTheThumbnail_WhenAPictureIsAdded()
    {
        var user = await SignInWithProductAsync(WebUrl);
        var form = await OpenFormAsync();
        var pictures = new ItemPicturesElement(form);

        await pictures.AddAsync(GreenFile);
        await Expect(pictures.All).ToHaveCountAsync(2);
        await pictures.ExpectThumbnailAsync(PictureNames.Web);
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick' updated.");
        (await user.GetProductAsync(ProductName)).Should().BeEquivalentTo(new { ThumbnailUrl = WebUrl, ThumbnailPictureKey = (Guid?)null });
        await App.OpenAsync("/products");
        await Thumbnail.ExpectToShowUrlAsync(WebUrl);
    }

    [Fact]
    public async Task ChooseThumbnail_BetweenWebAndOwnPicture_SwitchesBothWays()
    {
        var user = await SignInWithProductAsync(WebUrl, TestPictures.Green);

        await ChooseThumbnailAsync(PictureNames.First);
        await Thumbnail.ExpectToShowAsync(TestPictures.Green);

        await ChooseThumbnailAsync(PictureNames.Web);
        await Thumbnail.ExpectToShowUrlAsync(WebUrl);
        (await user.GetProductAsync(ProductName)).PictureKeys.Should().ContainSingle();
    }

    [Fact]
    public async Task DeleteWebPicture_MakesTheFirstOwnPictureTheThumbnail()
    {
        var user = await SignInWithProductAsync(WebUrl, TestPictures.Green, TestPictures.Blue);
        var form = await OpenFormAsync();
        var pictures = new ItemPicturesElement(form);

        await pictures.DeleteButton(PictureNames.Web).ClickAsync();
        var question = App.Dialog("Delete");
        await Expect(question.Root).ToContainTextAsync("Are you sure you want to delete the Web picture?");
        await question.ConfirmAsync("Delete");
        await pictures.ExpectThumbnailAsync(PictureNames.First);
        await form.SaveAsync();

        await Thumbnail.ExpectToShowAsync(TestPictures.Green);
        (await user.GetProductAsync(ProductName)).ThumbnailUrl.Should().BeNull();
    }

    private async Task ChooseThumbnailAsync(string picture)
    {
        var form = await OpenFormAsync();
        await new ItemPicturesElement(form).ThumbnailButton(picture).ClickAsync();
        await form.SaveAsync();
    }
}
