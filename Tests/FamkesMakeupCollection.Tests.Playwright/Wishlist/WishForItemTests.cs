using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Wishlist;

public sealed class WishForItemTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private WishlistPage Wishlist => new(Page);

    [Fact]
    public async Task WishForAProduct_PutsItOnTheWishlist()
    {
        var user = await SignInAsync();
        var dialog = await OpenFormAsync("Wish for a product", "Add product to wishlist");

        await dialog.FillAsync("Name", "Velvet Lipstick");
        await dialog.FillAsync("Brand", "Bloomly");
        await dialog.ChooseAsync("Category", "Lips");
        await dialog.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick' added.");
        await Expect(Wishlist.Group("Products", 1)).ToBeVisibleAsync();
        await Expect(App.Item("Velvet Lipstick").Subtitle).ToHaveTextAsync("Bloomly");
        (await user.GetProductAsync("Velvet Lipstick")).Status.Should().Be(CollectionStatus.Wishlist);
    }

    [Fact]
    public async Task WishForATool_PutsItOnTheWishlist()
    {
        var user = await SignInAsync();
        var dialog = await OpenFormAsync("Wish for a tool", "Add tool to wishlist");

        await dialog.FillAsync("Name", "Blending Sponge");
        await dialog.ChooseAsync("Type", "Sponge or puff");
        await dialog.SaveAsync();

        await App.ExpectMessageAsync("'Blending Sponge' added.");
        await Expect(Wishlist.Group("Tools", 1)).ToBeVisibleAsync();
        await Expect(App.Item("Blending Sponge").Tags).ToHaveTextAsync(["Sponge or puff"]);
        (await user.GetToolAsync("Blending Sponge")).Status.Should().Be(CollectionStatus.Wishlist);
    }

    [Theory]
    [InlineData("Wish for a product", "Add product to wishlist")]
    [InlineData("Wish for a tool", "Add tool to wishlist")]
    public async Task WishForAnItem_AsksNothingAboutThePurchase(string button, string title)
    {
        await SignInAsync();

        var dialog = await OpenFormAsync(button, title);

        await Expect(dialog.Field("Status")).ToHaveValueAsync("Wishlist");
        await Expect(dialog.Field("Purchase date")).ToBeHiddenAsync();
        await Expect(dialog.Field("Price paid")).ToBeHiddenAsync();
        await Expect(dialog.Field("Retail price")).ToBeVisibleAsync();
        await Expect(dialog.Option("Secondhand")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task WishForAProduct_Cancelled_AddsNothing()
    {
        var user = await SignInAsync();
        var dialog = await OpenFormAsync("Wish for a product", "Add product to wishlist");

        await dialog.FillAsync("Name", "Velvet Lipstick");
        await dialog.FillAsync("Brand", "Bloomly");
        await dialog.ChooseAsync("Category", "Lips");
        await dialog.ConfirmAsync("Cancel");

        await Expect(App.EmptyState.Root.GetByText("Nothing on the wishlist yet")).ToBeVisibleAsync();
        (await user.GetProductsAsync()).Should().BeEmpty();
    }

    private async Task<DialogElement> OpenFormAsync(string button, string title)
    {
        await App.OpenAsync("/wishlist");
        await App.Button(button).ClickAsync();
        return App.Dialog(title);
    }
}
