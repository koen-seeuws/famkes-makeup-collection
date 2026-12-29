using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

public sealed class ProductCardTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    [Fact]
    public async Task Card_ShowsBrandAndShade()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Shade = "04 Rosewood" });
        await App.OpenAsync("/products");

        await Expect(App.Item("Velvet Lipstick").Subtitle).ToHaveTextAsync("Bloomly · 04 Rosewood");
    }

    [Fact]
    public async Task Card_TagsTypeQuantityUsageStatusAndWhenToUseItBy()
    {
        var useBy = Today.AddDays(30);
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with
        {
            Type = "Liquid lipstick",
            Quantity = 3,
            UsageStatus = UsageStatus.InUse,
            ExpiresOn = useBy
        });
        await App.OpenAsync("/products");

        await Expect(App.Item("Velvet Lipstick").Tags).ToHaveTextAsync(["Liquid lipstick", "×3", "In use", $"Use by {useBy:dd/MM/yyyy}"]);
    }

    [Fact]
    public async Task Card_OfAPlainProduct_HasNothingExtra()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");
        var card = App.Item("Velvet Lipstick");

        await Expect(card.Subtitle).ToHaveTextAsync("Bloomly");
        await Expect(card.Tags).ToHaveTextAsync(["Lips"]);
        await Expect(card.Price).ToBeHiddenAsync();
        await Expect(card.NotesIcon).ToBeHiddenAsync();
        await Expect(card.WishlistBadge).ToBeHiddenAsync();
        await Expect(card.GotItButton).ToBeHiddenAsync();
    }

    /// <summary>It only matters how long a product keeps while somebody can still use it.</summary>
    [Theory]
    [InlineData(CollectionStatus.Owned, UsageStatus.InUse, "Eyes", "In use", "Past its best")]
    [InlineData(CollectionStatus.Owned, null, "Eyes", "Past its best")]
    [InlineData(CollectionStatus.Owned, UsageStatus.Finished, "Eyes", "Finished")]
    [InlineData(CollectionStatus.Owned, UsageStatus.Decluttered, "Eyes", "Decluttered")]
    [InlineData(CollectionStatus.Wishlist, null, "Eyes")]
    public async Task Card_OfAProductPastItsBest_SaysSoWhileItIsUsed(CollectionStatus status, UsageStatus? usageStatus, params string[] tags)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Lash Drama", category: ProductCategory.Eyes) with
        {
            Status = status,
            UsageStatus = usageStatus,
            ExpiresOn = Today.AddDays(-1)
        });

        await App.OpenAsync("/products");

        await Expect(App.Item("Lash Drama").Tags).ToHaveTextAsync(tags);
    }

    [Fact]
    public async Task Card_OfAProductThatKeepsLonger_SaysNothingAboutIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { ExpiresOn = Today.AddDays(90) });

        await App.OpenAsync("/products");

        await Expect(App.Item("Velvet Lipstick").Tags).ToHaveTextAsync(["Lips"]);
    }

    [Fact]
    public async Task Card_WithAnUprightPicture_KeepsTheSquareAreaForIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"), TestPictures.Green);
        await App.OpenAsync("/products");

        await App.Item("Velvet Lipstick").Picture.ExpectToBeLoadedAsync();

        var area = (await App.Item("Velvet Lipstick").Root.Locator(".item-card-media").BoundingBoxAsync())!;
        area.Height.Should().BeApproximately(area.Width, 2);
    }

    [Fact]
    public async Task Card_OnlyOffersToOpenTheProduct()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { PurchasePrice = 24.95m, Notes = "From the flea market." });
        await App.OpenAsync("/products");

        await Expect(App.Item("Velvet Lipstick").OpenButton).ToBeVisibleAsync();
        await Expect(App.Item("Velvet Lipstick").Buttons).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task Card_ShowsThePricePaid()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { PurchasePrice = 39.95m });
        await App.OpenAsync("/products");

        await Expect(App.Item("Velvet Lipstick").Price).ToHaveTextAsync("39,95 €");
    }

    [Fact]
    public async Task Card_WithNotes_ShowsThemWhenPointingAtTheIcon()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Notes = "From the flea market." });
        await App.OpenAsync("/products");

        await App.Item("Velvet Lipstick").NotesIcon.HoverAsync();

        await Expect(Page.GetByText("From the flea market.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Card_OfAWishlistProduct_HasABadge()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Status = CollectionStatus.Wishlist });
        await App.OpenAsync("/products");

        await Expect(App.Item("Velvet Lipstick").WishlistBadge).ToBeVisibleAsync();
        await Expect(App.Item("Velvet Lipstick").GotItButton).ToBeVisibleAsync();
    }
}
