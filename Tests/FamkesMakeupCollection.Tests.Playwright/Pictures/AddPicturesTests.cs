using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Pictures;

public sealed class AddPicturesTests(TestEnvironment environment) : PicturesTest(environment)
{
    [Fact]
    public async Task AddPictures_SeveralAtOnce_ShowsThemInOrder()
    {
        await SignInWithProductAsync();
        var form = await OpenFormAsync();

        await new ItemPicturesElement(form).AddAsync(GreenFile, BlueFile);
        await Expect(new ItemPicturesElement(form).All).ToHaveCountAsync(2);
        await form.SaveAsync();

        await Thumbnail.ExpectToShowAsync(TestPictures.Green);
        var pictures = new ItemPicturesElement(await App.OpenDetailsAsync(ProductName));
        await Expect(pictures.All).ToHaveCountAsync(2);
        await pictures.Image(PictureNames.First).ExpectToShowAsync(TestPictures.Green);
        await pictures.Image(PictureNames.Second).ExpectToShowAsync(TestPictures.Blue);
    }

    [Fact]
    public async Task AddPicture_ToANewProduct_IsItsThumbnail()
    {
        await SignInAsync();
        var form = await App.OpenAddFormAsync("/products", "Add product");
        await form.FillAsync("Name", "Something new");
        await form.FillAsync("Brand", "Bloomly");
        await form.ChooseAsync("Category", "Lips");

        await new ItemPicturesElement(form).AddAsync(GreenFile);
        await form.SaveAsync();

        await App.Item("Something new").Picture.ExpectToShowAsync(TestPictures.Green);
    }

    [Fact]
    public async Task AddPicture_ToANewTool_IsItsThumbnail()
    {
        await SignInAsync();
        var form = await App.OpenAddFormAsync("/tools", "Add tool");
        await form.FillAsync("Name", "Something new");

        await new ItemPicturesElement(form).AddAsync(GreenFile);
        await form.SaveAsync();

        await App.Item("Something new").Picture.ExpectToShowAsync(TestPictures.Green);
    }

    [Fact]
    public async Task AddPicture_ToAToolWithPictures_KeepsTheOthers()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush"), TestPictures.Green);
        await App.OpenAsync("/tools");
        var form = await App.OpenEditFormAsync("Fan Brush");

        await new ItemPicturesElement(form).AddAsync(BlueFile);
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Fan Brush' updated.");
        (await user.GetToolAsync("Fan Brush")).PictureKeys.Should().HaveCount(2);
        await App.OpenAsync("/tools");
        await App.Item("Fan Brush").Picture.ExpectToShowAsync(TestPictures.Green);
    }

    [Fact]
    public async Task TakePicture_AddsIt()
    {
        await SignInWithProductAsync();
        var form = await OpenFormAsync();

        await new ItemPicturesElement(form).TakeAsync(BlueFile);
        await form.SaveAsync();

        await Thumbnail.ExpectToShowAsync(TestPictures.Blue);
    }

    [Fact]
    public async Task AddPicture_NotSavedYet_IsOnlyInTheForm()
    {
        var user = await SignInWithProductAsync();
        var form = await OpenFormAsync();
        var pictures = new ItemPicturesElement(form);

        await pictures.AddAsync(GreenFile);
        await pictures.Image(PictureNames.First).ExpectToShowAsync(TestPictures.Green);

        (await user.GetProductAsync(ProductName)).PictureKeys.Should().BeEmpty();
        await form.ConfirmAsync("Cancel");
        await Expect(App.Item(ProductName).Root).ToBeVisibleAsync();
        await Expect(Thumbnail).ToHaveCountAsync(0);
        (await user.GetProductAsync(ProductName)).PictureKeys.Should().BeEmpty();
    }

    [Fact]
    public async Task AddPictures_WithAFileThatIsNoPicture_AddsTheOthers()
    {
        await SignInWithProductAsync();
        var pictures = new ItemPicturesElement(await OpenFormAsync());

        await pictures.AddAsync(TestPictures.File("notes.png", "Not a picture."u8.ToArray()), BlueFile);

        await App.ExpectMessageAsync("'notes.png' could not be read as a picture. Try a JPEG or PNG.");
        await pictures.Image(PictureNames.First).ExpectToShowAsync(TestPictures.Blue);
        await Expect(pictures.All).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task AddPictures_MoreThanFit_AddsTheFirstOnes()
    {
        await SignInWithProductAsync(pictures: Enumerable.Repeat(TestPictures.Red, CollectionItemLimits.MaxPictures - 2));
        var pictures = new ItemPicturesElement(await OpenFormAsync());

        await pictures.AddAsync(BlueFile, GreenFile, BlueFile);

        await App.ExpectMessageAsync("An item can have 20 pictures: only the first 2 are added.");
        await pictures.Image("own picture 20").ExpectToShowAsync(TestPictures.Green);
        await Expect(pictures.All).ToHaveCountAsync(20);
    }

    [Fact]
    public async Task AddPictures_AtTheMaximum_IsPossibleAgainAfterDeletingOne()
    {
        await SignInWithProductAsync(pictures: Enumerable.Repeat(TestPictures.Red, CollectionItemLimits.MaxPictures));
        var form = await OpenFormAsync();
        var pictures = new ItemPicturesElement(form);
        await Expect(form.Root.GetByText("That is the most pictures one item can have (20). Delete one to add another.")).ToBeVisibleAsync();
        await Expect(pictures.AddPicturesButton).ToBeHiddenAsync();

        await pictures.DeleteAsync(PictureNames.First);

        await Expect(pictures.AddPicturesButton).ToBeVisibleAsync();
        await Expect(pictures.All).ToHaveCountAsync(19);
    }
}
