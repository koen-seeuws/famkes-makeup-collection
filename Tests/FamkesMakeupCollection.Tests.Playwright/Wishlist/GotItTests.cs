using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Wishlist;

public sealed class GotItTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    [Fact]
    public async Task GotIt_ForAProduct_MovesItToTheCollection()
    {
        var user = await SignInAsync();
        await user.WishForAsync(CollectionItemType.Product, "Velvet Lipstick");
        var today = Today;

        var dialog = await OpenGotItAsync("/wishlist", "Velvet Lipstick");
        await dialog.FillAsync("Price paid", "19,99");
        await dialog.Option("Secondhand").ClickAsync();
        await dialog.AddToCollectionAsync();

        await ExpectOffTheWishlistAsync("Velvet Lipstick");
        (await user.GetProductAsync("Velvet Lipstick")).Should().BeEquivalentTo(new
        {
            Status = CollectionStatus.Owned,
            UsageStatus = UsageStatus.InUse,
            PurchaseDate = today,
            PurchasePrice = 19.99m,
            PurchaseOrigin = PurchaseOrigin.Secondhand
        });
    }

    [Fact]
    public async Task GotIt_ForAProductWithARetailPrice_MentionsAndKeepsIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Status = CollectionStatus.Wishlist, RetailPrice = 24.99m });

        var dialog = await OpenGotItAsync("/wishlist", "Velvet Lipstick");
        await Expect(dialog.Root.GetByText("The retail price is 24,99 €")).ToBeVisibleAsync();
        await dialog.FillAsync("Price paid", "19,99");
        await dialog.AddToCollectionAsync();

        await ExpectOffTheWishlistAsync("Velvet Lipstick");
        (await user.GetProductAsync("Velvet Lipstick")).Should().BeEquivalentTo(new { RetailPrice = 24.99m, PurchasePrice = 19.99m });
    }

    [Fact]
    public async Task GotIt_ForATool_MovesItToTheCollection()
    {
        var user = await SignInAsync();
        await user.WishForAsync(CollectionItemType.Tool, "Fan Brush");

        var dialog = await OpenGotItAsync("/wishlist", "Fan Brush");
        await dialog.FillAsync("Price paid", "45.5");
        await dialog.Option("New").ClickAsync();
        await dialog.AddToCollectionAsync();

        await ExpectOffTheWishlistAsync("Fan Brush");
        (await user.GetToolAsync("Fan Brush")).Should().BeEquivalentTo(new
        {
            Status = CollectionStatus.Owned,
            PurchasePrice = 45.5m,
            PurchaseOrigin = PurchaseOrigin.New
        });
    }

    [Theory]
    [InlineData("/products", CollectionItemType.Product)]
    [InlineData("/tools", CollectionItemType.Tool)]
    public async Task GotIt_InTheCollection_ShowsThePriceInsteadOfTheWishlistBadge(string path, CollectionItemType kind)
    {
        var user = await SignInAsync();
        await user.WishForAsync(kind, "Velvet Lipstick");

        var dialog = await OpenGotItAsync(path, "Velvet Lipstick");
        await Expect(App.Item("Velvet Lipstick").WishlistBadge).ToBeVisibleAsync();
        await dialog.FillAsync("Price paid", "19.99");
        await dialog.AddToCollectionAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick' is now part of the collection!");
        await Expect(App.Item("Velvet Lipstick").Price).ToContainTextAsync("19,99");
        await Expect(App.Item("Velvet Lipstick").WishlistBadge).ToBeHiddenAsync();
        await Expect(App.Item("Velvet Lipstick").GotItButton).ToBeHiddenAsync();
    }

    [Fact]
    public async Task GotIt_OnAnEarlierDate_KeepsThatDate()
    {
        var user = await SignInAsync();
        await user.WishForAsync(CollectionItemType.Product, "Velvet Lipstick");
        var lastMonth = Today.AddMonths(-1);
        var date = new DateOnly(lastMonth.Year, lastMonth.Month, 15);

        var dialog = await OpenGotItAsync("/wishlist", "Velvet Lipstick");
        await dialog.PickDateInPreviousMonthAsync(date);
        await dialog.AddToCollectionAsync();

        await ExpectOffTheWishlistAsync("Velvet Lipstick");
        (await user.GetProductAsync("Velvet Lipstick")).PurchaseDate.Should().Be(date);
    }

    [Fact]
    public async Task GotIt_WithoutADateAndWithAPriceThatCanNotBeRead_SaysWhatIsWrong()
    {
        var user = await SignInAsync();
        await user.WishForAsync(CollectionItemType.Product, "Velvet Lipstick");

        var dialog = await OpenGotItAsync("/wishlist", "Velvet Lipstick");
        await dialog.FillAsync("Purchase date", "");
        await dialog.FillAsync("Price paid", "20 or so");
        await dialog.Button("Add to collection").ClickAsync();

        await Expect(dialog.Root.GetByText("Enter the purchase date.")).ToBeVisibleAsync();
        await Expect(dialog.Root.GetByText("Enter an amount, e.g. 22,95.")).ToBeVisibleAsync();
        await Expect(dialog.Field("Purchase date")).ToBeFocusedAsync();
        (await user.GetProductAsync("Velvet Lipstick")).Status.Should().Be(CollectionStatus.Wishlist);
    }

    [Fact]
    public async Task GotIt_Cancelled_KeepsTheProductOnTheWishlist()
    {
        var user = await SignInAsync();
        await user.WishForAsync(CollectionItemType.Product, "Velvet Lipstick");

        var dialog = await OpenGotItAsync("/wishlist", "Velvet Lipstick");
        await dialog.FillAsync("Price paid", "19.99");
        await dialog.Button("Cancel").ClickAsync();

        await Expect(dialog.Root).ToBeHiddenAsync();
        await Expect(App.Item("Velvet Lipstick").Root).ToBeVisibleAsync();
        (await user.GetProductAsync("Velvet Lipstick")).Should().BeEquivalentTo(new
        {
            Status = CollectionStatus.Wishlist,
            PurchasePrice = (decimal?)null
        });
    }

    private async Task<AcquireDialogElement> OpenGotItAsync(string path, string item)
    {
        await App.OpenAsync(path);
        await App.Item(item).GotItButton.ClickAsync();
        return new AcquireDialogElement(App);
    }

    /// <summary>For a test with a single item on the wishlist.</summary>
    private async Task ExpectOffTheWishlistAsync(string item)
    {
        await App.ExpectMessageAsync($"'{item}' is now part of the collection!");
        await Expect(App.ItemTitles).ToHaveCountAsync(0);
    }
}
