using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Pictures;

public sealed class DeletePicturesTests(TestEnvironment environment) : PicturesTest(environment)
{
    [Fact]
    public async Task DeletePicture_ThatIsTheThumbnail_ShowsTheNextOne()
    {
        var user = await SignInWithProductAsync(pictures: [TestPictures.Green, TestPictures.Blue]);
        var keys = (await user.GetProductAsync(ProductName)).PictureKeys;
        var form = await OpenFormAsync();

        await new ItemPicturesElement(form).DeleteAsync(PictureNames.First);
        await form.SaveAsync();

        await Thumbnail.ExpectToShowAsync(TestPictures.Blue);
        (await user.GetProductAsync(ProductName)).PictureKeys.Should().Equal(keys[1]);
    }

    [Fact]
    public async Task DeletePicture_TheLastOneOfATool_LeavesItWithoutPicture()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush"), TestPictures.Green);
        await App.OpenAsync("/tools");
        await App.Item("Fan Brush").Picture.ExpectToShowAsync(TestPictures.Green);
        var form = await App.OpenEditFormAsync("Fan Brush");

        await new ItemPicturesElement(form).DeleteAsync(PictureNames.First);
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Fan Brush' updated.");
        await Expect(App.Item("Fan Brush").Root).ToBeVisibleAsync();
        await Expect(App.Item("Fan Brush").Picture).ToHaveCountAsync(0);
        (await user.GetToolAsync("Fan Brush")).PictureKeys.Should().BeEmpty();
    }

    [Fact]
    public async Task DeletePicture_NotConfirmed_KeepsIt()
    {
        await SignInWithProductAsync(pictures: [TestPictures.Green, TestPictures.Blue]);
        var pictures = new ItemPicturesElement(await OpenFormAsync());

        await pictures.DeleteButton(PictureNames.First).ClickAsync();
        var question = App.Dialog("Delete");
        await Expect(question.Root.GetByText("Are you sure you want to delete own picture 1?")).ToBeVisibleAsync();
        await question.ConfirmAsync("Cancel");

        await Expect(pictures.All).ToHaveCountAsync(2);
        await pictures.Image(PictureNames.First).ExpectToShowAsync(TestPictures.Green);
    }

    [Fact]
    public async Task ChangePictures_Cancelled_KeepsEverythingAsItWas()
    {
        var user = await SignInWithProductAsync(WebUrl, TestPictures.Green, TestPictures.Blue);
        var before = await user.GetProductAsync(ProductName);
        var form = await OpenFormAsync();
        var pictures = new ItemPicturesElement(form);

        await pictures.DeleteAsync(PictureNames.Web);
        await pictures.DeleteAsync(PictureNames.First);
        await Expect(pictures.All).ToHaveCountAsync(1);
        await form.ConfirmAsync("Cancel");

        await Thumbnail.ExpectToShowUrlAsync(WebUrl);
        (await user.GetProductAsync(ProductName)).Should().BeEquivalentTo(before);
        var details = await App.OpenDetailsAsync(ProductName);
        await Expect(new ItemPicturesElement(details).All).ToHaveCountAsync(3);
    }
}
