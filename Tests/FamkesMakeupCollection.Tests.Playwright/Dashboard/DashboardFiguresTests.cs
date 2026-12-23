using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Dashboard;

/// <summary>The figures at the top of the dashboard.</summary>
public sealed class DashboardFiguresTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private DashboardPage Dashboard => new(Page);

    [Fact]
    public async Task Products_CountsEveryOwnedProductAndTheirBrands()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Quantity = 2 });
        await user.AddAsync(Items.Product("Silk Blush"));
        await user.AddAsync(Items.Product("Cloud Cream", "Petalis"));
        await user.AddAsync(Items.Product("Dew Mist", "Aurelle") with { Status = CollectionStatus.Wishlist });

        await App.OpenAsync("/");

        await Expect(Dashboard.Stat("Products").Value).ToHaveTextAsync("4");
        await Expect(Dashboard.Stat("Products").Detail).ToHaveTextAsync("of 2 brands");
    }

    [Fact]
    public async Task Tools_CountsEveryOwnedTool()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Powder Puff") with { Quantity = 2 });
        await user.AddAsync(Items.Tool("Fan Brush"));
        await user.AddAsync(Items.Tool("Lash Curler") with { Status = CollectionStatus.Wishlist });

        await App.OpenAsync("/");

        await Expect(Dashboard.Stat("Tools").Value).ToHaveTextAsync("3");
    }

    [Fact]
    public async Task Wishlist_CountsEverythingThatIsWishedFor()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.AddAsync(Items.Product("Silk Blush") with { Status = CollectionStatus.Wishlist });
        await user.AddAsync(Items.Product("Cloud Cream") with { Status = CollectionStatus.Wishlist });
        await user.AddAsync(Items.Tool("Fan Brush") with { Status = CollectionStatus.Wishlist });

        await App.OpenAsync("/");

        await Expect(Dashboard.Stat("On the wishlist").Value).ToHaveTextAsync("3");
        await Expect(Dashboard.Stat("On the wishlist").Detail).ToHaveTextAsync("2 products, 1 tool");
    }

    [Fact]
    public async Task TotalSpent_AddsUpThePricesOfEverythingOwned()
    {
        var user = await SignInAsync();
        // The price of several is what all of them cost together.
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Quantity = 2, PurchasePrice = 19.95m });
        await user.AddAsync(Items.Product("Silk Blush"));
        await user.AddAsync(Items.Product("Cloud Cream") with { PurchasePrice = 205.50m });
        await user.AddAsync(Items.Tool("Fan Brush") with { PurchasePrice = 60 });
        await user.AddAsync(Items.Tool("Hair Dryer", ToolType.Device) with { Status = CollectionStatus.Wishlist, PurchasePrice = 500 });

        await App.OpenAsync("/");

        await Expect(Dashboard.Stat("Total spent").Value).ToContainTextAsync("285,45");
    }

    [Fact]
    public async Task Figures_AreAboutTheUsersOwnCollectionOnly()
    {
        var other = await CreateUserAsync("Sofie");
        await other.AddAsync(Items.Product("Silk Blush") with { PurchasePrice = 70 });
        await other.AddAsync(Items.Tool("Fan Brush"));
        var user = await SignInAsync();
        await other.ShareWithAsync(user, CollectionRole.Editor);
        await user.AddAsync(Items.Product("Velvet Lipstick") with { PurchasePrice = 19.95m });

        await App.OpenAsync("/");

        await Expect(Dashboard.Stat("Products").Value).ToHaveTextAsync("1");
        await Expect(Dashboard.Stat("Tools").Value).ToHaveTextAsync("0");
        await Expect(Dashboard.Stat("Total spent").Value).ToContainTextAsync("19,95");
    }
}
