using System.Net;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Pictures;

public sealed class SharedPicturesTests(TestEnvironment environment) : PicturesTest(environment)
{
    [Fact]
    public async Task Viewer_SeesThePictures_ButCannotChangeThem()
    {
        var (_, details) = await OpenSharedDetailsAsync(CollectionRole.Viewer);
        var pictures = new ItemPicturesElement(details);

        await Thumbnail.ExpectToShowAsync(TestPictures.Green);
        await pictures.Image(PictureNames.First).ExpectToShowAsync(TestPictures.Green);
        await pictures.Image(PictureNames.Second).ExpectToShowAsync(TestPictures.Blue);
        await Expect(pictures.ThumbnailButton(PictureNames.First)).ToHaveCountAsync(0);
        await Expect(pictures.DeleteButton(PictureNames.First)).ToHaveCountAsync(0);
        await Expect(pictures.AddPicturesButton).ToHaveCountAsync(0);
        await Expect(details.Button("Close")).ToBeVisibleAsync();
        await Expect(details.Button("Edit")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Editor_ChangesThePictures()
    {
        var (owner, form) = await OpenSharedDetailsAsync(CollectionRole.Editor);
        var before = await owner.GetProductAsync(ProductName);
        await form.EditAsync();
        var pictures = new ItemPicturesElement(form);

        await pictures.DeleteAsync(PictureNames.First);
        await pictures.AddAsync(GreenFile);
        await Expect(pictures.All).ToHaveCountAsync(2);
        await form.SaveAsync();

        await Thumbnail.ExpectToShowAsync(TestPictures.Blue);
        var after = await owner.GetProductAsync(ProductName);
        after.PictureKeys.Should().HaveCount(2).And.StartWith(before.PictureKeys[1]);
    }

    [Fact]
    public async Task Picture_IsOnlyAvailable_ToWhomTheCollectionIsSharedWith()
    {
        var owner = await CreateUserAsync("Emma");
        await owner.AddAsync(Items.Product(ProductName), TestPictures.Green);
        var product = await owner.GetProductAsync(ProductName);
        var picture = $"/api/pictures/{CollectionItemType.Product}/{product.Key}/{product.PictureKeys.Single()}";
        var viewer = await CreateUserAsync("Lotte");
        await owner.ShareWithAsync(viewer, CollectionRole.Viewer);

        (await GetStatusAsync(picture)).Should().Be(HttpStatusCode.Unauthorized);

        await SignInAsync(owner);
        (await GetStatusAsync(picture)).Should().Be(HttpStatusCode.OK);

        await SignInAsync(viewer);
        (await GetStatusAsync(picture)).Should().Be(HttpStatusCode.OK);

        await SignInAsync("Nora");
        (await GetStatusAsync(picture)).Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>Opens a product with a green and a blue picture, as somebody its collection is shared with.</summary>
    private async Task<(TestUser Owner, DialogElement Details)> OpenSharedDetailsAsync(CollectionRole role)
    {
        var owner = await CreateUserAsync("Sofie");
        await owner.AddAsync(Items.Product(ProductName), TestPictures.Green, TestPictures.Blue);
        await owner.ShareWithAsync(await SignInAsync(), role);

        await App.OpenAsync($"/products?collection={await owner.GetCollectionKeyAsync()}");
        return (owner, await App.OpenDetailsAsync(ProductName));
    }

    /// <summary>Asks for something with the cookies of the browser window.</summary>
    private async Task<HttpStatusCode> GetStatusAsync(string url) => (HttpStatusCode)(await Context.APIRequest.GetAsync(url)).Status;
}
