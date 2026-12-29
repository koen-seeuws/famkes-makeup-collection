using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Wishlist;

public sealed class WishlistItemTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Theory]
    [InlineData(CollectionItemType.Product, "Category", "Lips")]
    [InlineData(CollectionItemType.Tool, "Type", "Brush")]
    public async Task Open_ShowsTheDetails_WithoutAPurchase(CollectionItemType kind, string label, string value)
    {
        var user = await SignInAsync();
        await user.WishForAsync(kind, "Holy grail");
        await user.SetAddedAtAsync("Holy grail", new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc));
        await App.OpenAsync("/wishlist");

        var details = await App.OpenDetailsAsync("Holy grail");

        await Expect(details.Status).ToHaveTextAsync("Wishlist");
        await Expect(details.Detail(label)).ToHaveTextAsync(value);
        await Expect(details.Detail("Added on")).ToHaveTextAsync("23/12/2026");
        foreach (var purchase in new[] { "Condition", "Usage status", "Purchased", "Price paid", "Origin" })
            await Expect(details.Detail(purchase)).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(CollectionItemType.Product)]
    [InlineData(CollectionItemType.Tool)]
    public async Task Card_OnlyOffersToOpenOrGetTheItem(CollectionItemType kind)
    {
        var user = await SignInAsync();
        await user.WishForAsync(kind, "Holy grail");
        await App.OpenAsync("/wishlist");

        await Expect(App.Item("Holy grail").OpenButton).ToBeVisibleAsync();
        await Expect(App.Item("Holy grail").GotItButton).ToBeVisibleAsync();
        await Expect(App.Item("Holy grail").Buttons).ToHaveCountAsync(2);
    }

    [Fact]
    public async Task Edit_ToOwned_TakesTheProductOffTheWishlist()
    {
        var user = await SignInAsync();
        await user.WishForAsync(CollectionItemType.Product, "Velvet Lipstick");
        await App.OpenAsync("/wishlist");

        var dialog = await App.OpenEditFormAsync("Velvet Lipstick");
        await dialog.ChooseAsync("Status", "Owned");
        await dialog.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick' updated.");
        await Expect(App.EmptyState.Root.GetByText("Nothing on the wishlist yet")).ToBeVisibleAsync();
        (await user.GetProductAsync("Velvet Lipstick")).Status.Should().Be(CollectionStatus.Owned);
    }

    [Theory]
    [InlineData(CollectionItemType.Product, CollectionItemType.Tool, "No products on the wishlist.")]
    [InlineData(CollectionItemType.Tool, CollectionItemType.Product, "No tools on the wishlist.")]
    public async Task Delete_Confirmed_RemovesTheItem(CollectionItemType kind, CollectionItemType otherKind, string emptyText)
    {
        var user = await SignInAsync();
        await user.WishForAsync(kind, "Holy grail");
        await user.WishForAsync(otherKind, "Something else");
        await App.OpenAsync("/wishlist");

        var question = await App.AskToDeleteAsync("Holy grail");
        await question.ConfirmAsync("Delete");

        await App.ExpectMessageAsync("'Holy grail' deleted.");
        await Expect(App.Dialog("Holy grail").Root).ToBeHiddenAsync();
        await Expect(App.ItemTitles).ToHaveTextAsync(["Something else"]);
        await Expect(Page.GetByText(emptyText)).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Delete_Cancelled_KeepsTheItem()
    {
        var user = await SignInAsync();
        await user.WishForAsync(CollectionItemType.Product, "Velvet Lipstick");
        await App.OpenAsync("/wishlist");

        var question = await App.AskToDeleteAsync("Velvet Lipstick");
        await Expect(question.Root.GetByText("Are you sure you want to delete 'Velvet Lipstick'?")).ToBeVisibleAsync();
        await question.ConfirmAsync("Cancel");

        await Expect(App.Dialog("Velvet Lipstick").Button("Edit")).ToBeVisibleAsync();
        await Expect(App.Item("Velvet Lipstick").Root).ToBeVisibleAsync();
        (await user.GetProductsAsync()).Should().ContainSingle();
    }

    [Fact]
    public async Task Delete_ItemThatWasDeletedMeanwhile_SaysItNoLongerExists()
    {
        var user = await SignInAsync();
        await user.WishForAsync(CollectionItemType.Product, "Velvet Lipstick");
        await App.OpenAsync("/wishlist");
        var question = await App.AskToDeleteAsync("Velvet Lipstick");
        await user.DeleteProductAsync("Velvet Lipstick");

        await question.ConfirmAsync("Delete");

        await App.ExpectMessageAsync("That item no longer exists.");
        await Expect(App.Dialog("Velvet Lipstick").Root).ToBeHiddenAsync();
        await Expect(App.ItemTitles).ToHaveCountAsync(0);
    }
}
