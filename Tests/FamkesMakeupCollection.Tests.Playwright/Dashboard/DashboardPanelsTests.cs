using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Dashboard;

/// <summary>The panels below the figures: the brands, and how the products are divided. They link to those products.</summary>
public sealed class DashboardPanelsTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private DashboardPage Dashboard => new(Page);

    [Fact]
    public async Task Brands_CountOwnedAndWishedProducts()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Cloud Cream", "Petalis") with { Quantity = 2 });
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.AddAsync(Items.Product("Silk Blush", "BLOOMLY") with { Status = CollectionStatus.Wishlist });

        await App.OpenAsync("/");

        // The brand with the most products comes first.
        await Expect(Dashboard.BrandNames).ToHaveTextAsync(["Petalis", "Bloomly"]);
        await Expect(Dashboard.Brand("Bloomly").Products).ToHaveTextAsync("1");
        await Expect(Dashboard.Brand("Bloomly").WishedProducts).ToHaveTextAsync("1");
        await Expect(Dashboard.Brand("Petalis").Products).ToHaveTextAsync("2");
        await Expect(Dashboard.Brand("Petalis").WishedProducts).ToHaveTextAsync("0");
    }

    [Fact]
    public async Task Brands_MoreThanTen_AreShownWhenAskedFor()
    {
        var user = await SignInAsync();
        var brands = Enumerable.Range(1, 12).Select(number => $"Brand {number:00}").ToArray();
        foreach (var brand in brands)
            await user.AddAsync(Items.Product("Velvet Lipstick", brand));
        await App.OpenAsync("/");
        await Expect(Dashboard.BrandNames).ToHaveTextAsync(brands[..10]);

        await Dashboard.Brands.Button("Show all 12 brands").ClickAsync();
        await Expect(Dashboard.BrandNames).ToHaveTextAsync(brands);

        await Dashboard.Brands.Button("Show fewer").ClickAsync();
        await Expect(Dashboard.BrandNames).ToHaveTextAsync(brands[..10]);
    }

    [Fact]
    public async Task Brand_LeadsToItsProducts()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Cloud Cream", "Sun & Moon"));
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.AddAsync(Items.Product("Dew Mist", "Sun & Moon") with { Status = CollectionStatus.Wishlist });
        await App.OpenAsync("/");

        await DashboardPage.OpenProductsAsync(Dashboard.Brands.Root, "Sun & Moon");

        await ExpectProductsPageAsync("Cloud Cream", "Dew Mist");
        await Expect(App.Toolbar.Field("Brand")).ToHaveValueAsync("Sun & Moon");
    }

    [Fact]
    public async Task Categories_DivideTheOwnedProducts_TheBiggestFirst()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Silk Foundation", category: ProductCategory.Face));
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Quantity = 2 });
        await user.AddAsync(Items.Product("Mirror Gloss"));
        await user.AddAsync(Items.Product("Sunny Days", category: ProductCategory.SunCare) with { Status = CollectionStatus.Wishlist });

        await App.OpenAsync("/");

        await ExpectBreakdownAsync(Dashboard.Categories, "Lips 3", "Face 1");
    }

    [Fact]
    public async Task Categories_WithOnlyWishedProducts_SayThereAreNone()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Status = CollectionStatus.Wishlist });

        await App.OpenAsync("/");

        await Expect(Dashboard.Categories.GetByText("No products owned yet.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Category_LeadsToTheOwnedProductsOfThatCategory()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Silk Foundation", category: ProductCategory.Face));
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.AddAsync(Items.Product("Mirror Gloss") with { Status = CollectionStatus.Wishlist });
        await App.OpenAsync("/");

        await DashboardPage.OpenProductsAsync(Dashboard.Categories, "Lips");

        await ExpectProductsPageAsync("Velvet Lipstick");
        await Expect(App.Toolbar.Field("Category")).ToHaveValueAsync("Lips");
        await Expect(App.Toolbar.Option("Owned")).ToBeCheckedAsync();
    }

    [Fact]
    public async Task UsageStatus_DividesTheProductsThatHaveOne()
    {
        await AddProductsWithUsageStatusesAsync();

        await App.OpenAsync("/");

        await ExpectBreakdownAsync(Dashboard.UsageStatus,
            "Unopened 1 (25%)", "In use 2 (50%)", "Finished 1 (25%)", "Decluttered 0 (0%)");
        await Expect(Dashboard.UsageStatus.GetByText("1 product not tracked")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task UsageStatus_LeadsToTheProductsUsedThatFar()
    {
        await AddProductsWithUsageStatusesAsync();
        await App.OpenAsync("/");

        await DashboardPage.OpenProductsAsync(Dashboard.UsageStatus, "In use");

        await ExpectProductsPageAsync("Cloud Cream", "Dew Mist");
        await Expect(App.Toolbar.Field("Usage status")).ToHaveValueAsync("In use");
    }

    [Fact]
    public async Task UsageStatus_WithoutAny_ExplainsHowToSeeIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));

        await App.OpenAsync("/");

        await Expect(Dashboard.UsageStatus).ToContainTextAsync(
            "Set a usage status on the products (Unopened, In use, Finished...) to see it here.");
        await Expect(DashboardPage.Breakdown(Dashboard.UsageStatus)).ToHaveCountAsync(0);
    }

    private async Task AddProductsWithUsageStatusesAsync()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Airy Powder"));
        await user.AddAsync(Items.Product("Brow Wax") with { UsageStatus = UsageStatus.Unopened });
        await user.AddAsync(Items.Product("Cloud Cream") with { UsageStatus = UsageStatus.InUse });
        await user.AddAsync(Items.Product("Dew Mist") with { UsageStatus = UsageStatus.InUse });
        await user.AddAsync(Items.Product("Ever Gloss") with { UsageStatus = UsageStatus.Finished });
    }

    /// <summary>Checks all rows of a panel, e.g. "Lips 3".</summary>
    private static Task ExpectBreakdownAsync(ILocator panel, params string[] rows) =>
        Expect(DashboardPage.Breakdown(panel)).ToHaveTextAsync(rows, new LocatorAssertionsToHaveTextOptions { UseInnerText = true });

    private async Task ExpectProductsPageAsync(params string[] products)
    {
        await Expect(App.Heading).ToHaveTextAsync("Products");
        await App.ExpectProductsAsync(products);
    }
}
