using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Wishlist;

public sealed class WishlistPageTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private WishlistPage Wishlist => new(Page);

    [Fact]
    public async Task Wishlist_WithEveryKindOfItem_GroupsAndCountsThem()
    {
        var user = await SignInAsync();
        await user.WishForAsync(CollectionItemType.Tool, "Lash Curler");
        await user.WishForAsync(CollectionItemType.Product, "Velvet Lipstick");
        await user.WishForAsync(CollectionItemType.Product, "Silk Blush");
        await user.WishForAsync(CollectionItemType.Tool, "Blending Sponge");
        await user.WishForAsync(CollectionItemType.Product, "Morning Dew");

        await App.OpenAsync("/wishlist");

        await Expect(App.ItemTitles).ToHaveTextAsync(["Morning Dew", "Silk Blush", "Velvet Lipstick", "Blending Sponge", "Lash Curler"]);
        await Expect(Wishlist.Group("Products", 3)).ToBeVisibleAsync();
        await Expect(Wishlist.Group("Tools", 2)).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Wishlist_WithOnlyOwnedProducts_SaysThatNoneIsOnIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        // Shows when the page has loaded.
        await user.WishForAsync(CollectionItemType.Tool, "Fan Brush");

        await App.OpenAsync("/wishlist");

        await Expect(App.ItemTitles).ToHaveTextAsync(["Fan Brush"]);
        await Expect(Page.GetByText("No products on the wishlist.")).ToBeVisibleAsync();
        await Expect(Wishlist.Group("Products", 0)).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Wishlist_WithOnlyOwnedTools_SaysThatNoneIsOnIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush"));
        await user.WishForAsync(CollectionItemType.Product, "Velvet Lipstick");

        await App.OpenAsync("/wishlist");

        await Expect(App.ItemTitles).ToHaveTextAsync(["Velvet Lipstick"]);
        await Expect(Page.GetByText("No tools on the wishlist.")).ToBeVisibleAsync();
        await Expect(Wishlist.Group("Tools", 0)).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Wishlist_SameNameOfSeveralBrands_PutsTheBrandsInOrder()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Lip Balm", "Petalis") with { Status = CollectionStatus.Wishlist });
        await user.AddAsync(Items.Product("Lip Balm", "Aurelle") with { Status = CollectionStatus.Wishlist });

        await App.OpenAsync("/wishlist");

        await Expect(App.Item("Lip Balm").Subtitle).ToHaveTextAsync(["Aurelle", "Petalis"]);
    }

    /// <summary>Everything here is wished for, so the cards don't say so.</summary>
    [Fact]
    public async Task Card_ShowsWhatItIs_WithoutTheWishlistBadge()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with
        {
            Status = CollectionStatus.Wishlist,
            Type = "Liquid lipstick",
            Shade = "04 Rosewood"
        });
        await user.AddAsync(Items.Tool("Fan Brush") with { Status = CollectionStatus.Wishlist, Brand = "Petalis" });

        await App.OpenAsync("/wishlist");

        await Expect(App.Item("Velvet Lipstick").Subtitle).ToHaveTextAsync("Bloomly · 04 Rosewood");
        await Expect(App.Item("Velvet Lipstick").Tags).ToHaveTextAsync(["Liquid lipstick"]);
        await Expect(App.Item("Velvet Lipstick").WishlistBadge).ToHaveCountAsync(0);
        await Expect(App.Item("Fan Brush").Subtitle).ToHaveTextAsync("Petalis");
        await Expect(App.Item("Fan Brush").WishlistBadge).ToHaveCountAsync(0);
    }
}
