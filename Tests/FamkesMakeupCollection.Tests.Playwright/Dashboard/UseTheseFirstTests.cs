using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Dashboard;

/// <summary>The panel with the products that are past their best, or will be soon.</summary>
public sealed class UseTheseFirstTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);

    private DashboardPage Dashboard => new(Page);

    [Fact]
    public async Task UseTheseFirst_ListsWhatIsAlmostPastItsBest_TheOldestFirst()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { ExpiresOn = Today.AddDays(60) });
        await user.AddAsync(Items.Product("Cloud Cream") with { ExpiresOn = Today.AddDays(61) });
        await user.AddAsync(Items.Product("Lash Drama", category: ProductCategory.Eyes) with
        {
            Shade = "Deep Black",
            UsageStatus = UsageStatus.InUse,
            OpenedOn = new DateOnly(2024, 1, 31),
            PeriodAfterOpeningMonths = 1
        });
        await user.AddAsync(Items.Product("Silk Blush"));

        await App.OpenAsync("/");

        await Expect(Dashboard.UseSoonNames).ToHaveTextAsync(["Lash Drama", "Velvet Lipstick"]);
        await Expect(Dashboard.UseSoonDate("Lash Drama")).ToContainTextAsync("Past its best");
        await Expect(Dashboard.UseSoonDate("Lash Drama")).ToContainTextAsync("since 29/02/2024");
        await Expect(Dashboard.UseSoonDate("Velvet Lipstick")).ToContainTextAsync($"Use by {Today.AddDays(60):dd/MM/yyyy}");
        await Expect(Dashboard.UseSoon.GetByText("Bloomly · Deep Black")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task UseTheseFirst_LeavesOutWhatIsNoLongerUsedOrOnlyWishedFor()
    {
        var user = await SignInAsync();
        var expired = Items.Product("Velvet Lipstick") with { ExpiresOn = Today.AddDays(-1) };
        await user.AddAsync(expired with { UsageStatus = UsageStatus.Finished });
        await user.AddAsync(expired with { Name = "Silk Blush", UsageStatus = UsageStatus.Decluttered });
        await user.AddAsync(expired with { Name = "Cloud Cream", Status = CollectionStatus.Wishlist });

        await App.OpenAsync("/");

        await Expect(Dashboard.UseSoon).ToContainTextAsync("Nothing is past its best, or will be in the next 60 days.");
        await Expect(Dashboard.UseSoon).ToContainTextAsync("Fill in when you opened a product and how long it keeps");
        await Expect(Dashboard.UseSoonNames).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task UseTheseFirst_LeadsToTheProduct()
    {
        const string name = "Rosé & Shine 100% Balm";
        var user = await SignInAsync();
        await user.AddAsync(Items.Product(name) with { ExpiresOn = Today });
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/");

        await DashboardPage.OpenProductsAsync(Dashboard.UseSoon, name);

        await Expect(App.Heading).ToHaveTextAsync("Products");
        await App.ExpectProductsAsync(name);
        await Expect(App.SearchField).ToHaveValueAsync(name);
    }

    [Fact]
    public async Task UseTheseFirst_OfASharedCollection_LeadsToTheProductInThatCollection()
    {
        var owner = await CreateUserAsync("Sofie");
        await owner.AddAsync(Items.Product("Velvet Lipstick") with { ExpiresOn = Today });
        await owner.AddAsync(Items.Product("Silk Blush"));
        await owner.ShareWithAsync(await SignInAsync(), CollectionRole.Viewer);
        await App.OpenAsync($"/?collection={await owner.GetCollectionKeyAsync()}");

        await DashboardPage.OpenProductsAsync(Dashboard.UseSoon, "Velvet Lipstick");

        await Expect(new SharedCollectionElement(Page).Banner).ToContainTextAsync(owner.Name);
        await App.ExpectProductsAsync("Velvet Lipstick");
    }
}
