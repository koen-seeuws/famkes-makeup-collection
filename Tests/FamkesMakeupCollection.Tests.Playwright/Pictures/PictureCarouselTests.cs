using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Pictures;

public sealed class PictureCarouselTests(TestEnvironment environment) : PicturesTest(environment)
{
    private static readonly byte[][] ThreePictures = [TestPictures.Red, TestPictures.Green, TestPictures.Blue];

    [Fact]
    public async Task Details_BeginWithTheThumbnail()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product(ProductName) with { ThumbnailPictureIndex = 1 }, ThreePictures);

        var carousel = new PictureCarouselElement((await OpenDetailsAsync()).Root);

        await Expect(carousel.Count).ToHaveTextAsync("2 / 3");
        await ExpectInViewAsync(carousel, TestPictures.Green);
    }

    [Fact]
    public async Task NextAndPrevious_GoThroughThePictures_AndAroundTheEnds()
    {
        await SignInWithProductAsync(pictures: ThreePictures);
        var carousel = new PictureCarouselElement((await OpenDetailsAsync()).Root);
        await carousel.ExpectReadyAsync();
        await Expect(carousel.Count).ToHaveTextAsync("1 / 3");

        await carousel.NextButton.ClickAsync();
        await Expect(carousel.Count).ToHaveTextAsync("2 / 3");
        await ExpectInViewAsync(carousel, TestPictures.Green);

        await carousel.PreviousButton.ClickAsync();
        await carousel.PreviousButton.ClickAsync();
        await Expect(carousel.Count).ToHaveTextAsync("3 / 3");
        await ExpectInViewAsync(carousel, TestPictures.Blue);

        await carousel.NextButton.ClickAsync();
        await Expect(carousel.Count).ToHaveTextAsync("1 / 3");
        await ExpectInViewAsync(carousel, TestPictures.Red);
    }

    [Fact]
    public async Task ArrowKeys_InTheDetails_GoThroughThePictures()
    {
        await SignInWithProductAsync(pictures: ThreePictures);
        var carousel = new PictureCarouselElement((await OpenDetailsAsync()).Root);
        await carousel.ExpectReadyAsync();

        await carousel.NextButton.FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(carousel.Count).ToHaveTextAsync("2 / 3");
        await ExpectInViewAsync(carousel, TestPictures.Green);

        await Page.Keyboard.PressAsync("ArrowLeft");
        await Expect(carousel.Count).ToHaveTextAsync("1 / 3");
        await ExpectInViewAsync(carousel, TestPictures.Red);
    }

    [Fact]
    public async Task Swipe_ToThePictureAtTheEnd_CountsAlong()
    {
        await SignInWithProductAsync(pictures: ThreePictures);
        var carousel = new PictureCarouselElement((await OpenDetailsAsync()).Root);
        await carousel.ExpectReadyAsync();

        await carousel.SwipeToAsync(2);

        await Expect(carousel.Count).ToHaveTextAsync("3 / 3");
        await ExpectInViewAsync(carousel, TestPictures.Blue);
    }

    [Fact]
    public async Task Enlarge_ShowsThePictureInView_AndTheArrowKeysGoToTheOthers()
    {
        await SignInWithProductAsync(pictures: ThreePictures);
        var carousel = new PictureCarouselElement((await OpenDetailsAsync()).Root);
        await carousel.ExpectReadyAsync();
        await carousel.NextButton.ClickAsync();
        await Expect(carousel.Count).ToHaveTextAsync("2 / 3");

        await carousel.EnlargeAsync();
        await Enlarged.Carousel.ExpectReadyAsync();
        await Expect(Enlarged.Carousel.Count).ToHaveTextAsync("2 / 3");
        await ExpectInViewAsync(Enlarged.Carousel, TestPictures.Green);

        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Enlarged.Carousel.Count).ToHaveTextAsync("3 / 3");
        await ExpectInViewAsync(Enlarged.Carousel, TestPictures.Blue);

        await Page.Keyboard.PressAsync("ArrowLeft");
        await Expect(Enlarged.Carousel.Count).ToHaveTextAsync("2 / 3");
        await ExpectInViewAsync(Enlarged.Carousel, TestPictures.Green);
    }

    [Fact]
    public async Task Enlarge_FromTheListOfPictures_BeginsWithThatOne()
    {
        await SignInWithProductAsync(WebUrl, TestPictures.Green, TestPictures.Blue);
        var details = await OpenDetailsAsync();

        await new ItemPicturesElement(details).EnlargeButton(PictureNames.Second).ClickAsync();
        await Enlarged.Carousel.ExpectReadyAsync();
        await Expect(Enlarged.Carousel.Count).ToHaveTextAsync("3 / 3");
        await ExpectInViewAsync(Enlarged.Carousel, TestPictures.Blue);

        await Enlarged.Carousel.NextButton.ClickAsync();
        await Expect(Enlarged.Carousel.Count).ToHaveTextAsync("1 / 3");
        await Enlarged.Carousel.ImageInView.ExpectToShowUrlAsync(WebUrl);
    }

    [Fact]
    public async Task Enlarge_TheOnlyPicture_ShowsItWithoutArrows_AndEscapeGoesBackToTheDetails()
    {
        await SignInWithProductAsync(pictures: TestPictures.Green);
        var details = await OpenDetailsAsync();
        await Expect(details.Detail("Brand")).ToBeVisibleAsync();
        await Expect(new PictureCarouselElement(details.Root).Root).ToHaveCountAsync(0);

        await new ItemPicturesElement(details).EnlargeButton(PictureNames.First).ClickAsync();
        await Enlarged.Image.ExpectToShowAsync(TestPictures.Green);
        await Expect(Enlarged.Carousel.Root).ToHaveCountAsync(0);

        await Page.Keyboard.PressAsync("Escape");
        await Expect(Enlarged.Root).ToBeHiddenAsync();
        await Expect(details.Detail("Brand")).ToBeVisibleAsync();
    }

    /// <summary>Checks which picture the browser really shows, not only which one the app says is in view.</summary>
    private static async Task ExpectInViewAsync(PictureCarouselElement carousel, byte[] picture)
    {
        await Expect(carousel.ImageInView).ToBeInViewportAsync();
        await carousel.ImageInView.ExpectToShowAsync(picture);
    }
}
