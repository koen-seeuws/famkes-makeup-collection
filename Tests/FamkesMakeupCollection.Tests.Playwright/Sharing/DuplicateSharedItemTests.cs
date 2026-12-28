using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Sharing;

public sealed class DuplicateSharedItemTests(TestEnvironment environment) : SharingTest(environment)
{
    [Fact]
    public async Task Editor_Duplicating_AddsTheCopyToTheCollectionOfTheOwner()
    {
        var (owner, editor) = await SignInAsMemberAsync(CollectionRole.Editor);
        await owner.AddAsync(Items.Product("Velvet Lipstick") with
        {
            LabelKeys = await owner.AddLabelsAsync("Vegan"),
            PurchasePrice = 39.95m,
            Notes = "From the flea market."
        }, TestPictures.Green);
        await OpenCollectionOfAsync(owner, "/products");

        var form = await App.OpenDuplicateFormAsync("Velvet Lipstick", "product");
        await form.FillAsync("Name", "Velvet Lipstick Mini");
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick Mini' added.");
        await Expect(App.ItemTitles).ToHaveTextAsync(["Velvet Lipstick", "Velvet Lipstick Mini"]);
        var copy = await owner.GetProductAsync("Velvet Lipstick Mini");
        copy.Should().BeEquivalentTo(new { Labels = new[] { new { Name = "Vegan" } }, PurchasePrice = 39.95m, Notes = "From the flea market." });
        copy.PictureKeys.Should().ContainSingle();
        (await editor.GetProductsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Duplicating_GoingBackToTheOwnCollection_ClosesTheForm()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Editor);
        await owner.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");
        await SharedCollection.PickAsync(owner.Name);
        await App.OpenDuplicateFormAsync("Velvet Lipstick", "product");

        await Page.GoBackAsync();

        await Expect(SharedCollection.Banner).ToHaveCountAsync(0);
        await Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
        await App.Button("Add product").ClickAsync();
        await Expect(App.Dialog("Add product").Root).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("/products", "Velvet Lipstick")]
    [InlineData("/tools", "Fan Brush")]
    [InlineData("/wishlist", "Silk Blush")]
    public async Task Viewer_CanNotDuplicate(string path, string item)
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Viewer);
        await owner.AddAsync(Items.Product("Velvet Lipstick"));
        await owner.AddAsync(Items.Tool("Fan Brush"));
        await owner.AddAsync(Items.Product("Silk Blush") with { Status = CollectionStatus.Wishlist });
        await OpenCollectionOfAsync(owner, path);

        var details = await App.OpenDetailsAsync(item);

        await Expect(details.Button("Close")).ToBeVisibleAsync();
        await Expect(details.Button("Duplicate")).ToHaveCountAsync(0);
    }
}
