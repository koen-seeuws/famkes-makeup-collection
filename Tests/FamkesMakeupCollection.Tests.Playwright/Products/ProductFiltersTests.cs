using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

public sealed class ProductFiltersTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task Status_ShowsOwnedProductsTheWishlistOrBoth()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.AddAsync(Items.Product("Silk Blush") with { Status = CollectionStatus.Wishlist });
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Silk Blush", "Velvet Lipstick");

        await App.Toolbar.Option("Owned").ClickAsync();
        await App.ExpectProductsAsync("Velvet Lipstick");

        await App.Toolbar.Option("Wishlist").ClickAsync();
        await App.ExpectProductsAsync("Silk Blush");

        await App.Toolbar.Option("All").ClickAsync();
        await App.ExpectProductsAsync("Silk Blush", "Velvet Lipstick");
    }

    [Fact]
    public async Task Brand_OffersTheBrandsInUse_AndShowsOnlyProductsOfOne()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Silk Blush", "Petalis"));
        await user.AddAsync(Items.Product("Velvet Lipstick", "Bloomly"));
        await user.AddAsync(Items.Product("Velvet Gloss", "Bloomly"));
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Silk Blush", "Velvet Gloss", "Velvet Lipstick");

        await App.Toolbar.Field("Brand").ClickAsync();
        await Expect(App.Toolbar.ListOptions).ToHaveTextAsync(["All brands", "Bloomly", "Petalis"]);
        await App.Toolbar.ListOption("Bloomly").ClickAsync();

        await App.ExpectProductsAsync("Velvet Gloss", "Velvet Lipstick");
    }

    [Theory]
    [InlineData("Lips", "Velvet Lipstick")]
    [InlineData("Sun care", "Sunny Days")]
    [InlineData("All categories", "Sunny Days", "Velvet Lipstick")]
    [InlineData("Nails")]
    public async Task Category_ShowsOnlyProductsOfThatCategory(string category, params string[] expected)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.AddAsync(Items.Product("Sunny Days", category: ProductCategory.SunCare));
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Sunny Days", "Velvet Lipstick");

        await App.Toolbar.ChooseAsync("Category", category);

        await App.ExpectProductsAsync(expected);
    }

    [Fact]
    public async Task Type_OffersTheTypesInUse_AndShowsOnlyProductsOfOne()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Type = "Lipstick" });
        await user.AddAsync(Items.Product("Rosy Lipstick") with { Type = "lipstick" });
        await user.AddAsync(Items.Product("Mirror Gloss") with { Type = "Lip gloss" });
        await user.AddAsync(Items.Product("Day Cream"));
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Day Cream", "Mirror Gloss", "Rosy Lipstick", "Velvet Lipstick");

        // The same type, written with another case, is offered once.
        await App.Toolbar.Field("Type").ClickAsync();
        await Expect(App.Toolbar.ListOptions).ToHaveCountAsync(3);
        await App.Toolbar.ListOption("Lip gloss").ClickAsync();
        await App.ExpectProductsAsync("Mirror Gloss");

        await App.Toolbar.Field("Type").ClickAsync();
        await App.Toolbar.ListOptions.Last.ClickAsync();
        await App.ExpectProductsAsync("Rosy Lipstick", "Velvet Lipstick");

        await App.Button("Clear filters").ClickAsync();
        await App.ExpectProductsAsync("Day Cream", "Mirror Gloss", "Rosy Lipstick", "Velvet Lipstick");
        await Expect(App.Toolbar.Field("Type")).ToHaveValueAsync("All types");
    }

    /// <summary>A wished product has no usage status, but isn't one that somebody forgot to track either.</summary>
    [Theory]
    [InlineData("Unopened", "Brow Wax")]
    [InlineData("In use", "Cloud Cream")]
    [InlineData("Finished", "Dew Mist")]
    [InlineData("Decluttered", "Ever Gloss")]
    [InlineData("Not tracked", "Airy Powder")]
    public async Task UsageStatus_ShowsOnlyProductsUsedThatFar(string usageStatus, params string[] expected)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Airy Powder"));
        await user.AddAsync(Items.Product("Brow Wax") with { UsageStatus = UsageStatus.Unopened });
        await user.AddAsync(Items.Product("Cloud Cream") with { UsageStatus = UsageStatus.InUse });
        await user.AddAsync(Items.Product("Dew Mist") with { UsageStatus = UsageStatus.Finished });
        await user.AddAsync(Items.Product("Ever Gloss") with { UsageStatus = UsageStatus.Decluttered });
        await user.AddAsync(Items.Product("Fresh Tint") with { Status = CollectionStatus.Wishlist });
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Airy Powder", "Brow Wax", "Cloud Cream", "Dew Mist", "Ever Gloss", "Fresh Tint");

        await App.Toolbar.ChooseAsync("Usage status", usageStatus);

        await App.ExpectProductsAsync(expected);
    }

    [Fact]
    public async Task ColourFamily_OffersTheOnesInUse_AndShowsOnlyProductsOfThatColour()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { ColourFamilyKey = await user.GetColourFamilyKeyAsync("Red") });
        await user.AddAsync(Items.Product("Mirror Gloss") with { ColourFamilyKey = await user.GetColourFamilyKeyAsync("Purple") });
        await user.AddAsync(Items.Product("Day Cream"));
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Day Cream", "Mirror Gloss", "Velvet Lipstick");

        await App.Toolbar.ChooseAsync("Colour family", "Red");
        await App.ExpectProductsAsync("Velvet Lipstick");

        await App.Toolbar.ChooseAsync("Colour family", "All colour families");
        await App.ExpectProductsAsync("Day Cream", "Mirror Gloss", "Velvet Lipstick");
    }

    [Fact]
    public async Task Finish_ShowsOnlyProductsWithThatFinish()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { FinishKey = await user.GetFinishKeyAsync("Matte") });
        await user.AddAsync(Items.Product("Mirror Gloss") with { FinishKey = await user.GetFinishKeyAsync("Glossy") });
        await user.AddAsync(Items.Product("Day Cream"));
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Day Cream", "Mirror Gloss", "Velvet Lipstick");

        await App.Toolbar.ChooseAsync("Finish", "Matte");
        await App.ExpectProductsAsync("Velvet Lipstick");

        await App.Toolbar.ChooseAsync("Finish", "All finishes");
        await App.ExpectProductsAsync("Day Cream", "Mirror Gloss", "Velvet Lipstick");
    }

    [Fact]
    public async Task Labels_OffersTheLabelsInUse_AndShowsOnlyProductsThatHaveAllOfThem()
    {
        var user = await SignInAsync();
        var labels = await user.AddLabelsAsync("Vegan", "For parties", "Refillable");
        await user.AddAsync(Items.Product("Velvet Lipstick") with { LabelKeys = [labels[0], labels[1]] });
        await user.AddAsync(Items.Product("Mirror Gloss") with { LabelKeys = [labels[0]] });
        await user.AddAsync(Items.Product("Day Cream"));
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Day Cream", "Mirror Gloss", "Velvet Lipstick");

        await App.Toolbar.Field("Labels").ClickAsync();
        await Expect(App.Toolbar.ListOptions).ToHaveTextAsync(["For parties", "Vegan"]);
        await App.Toolbar.ListOption("Vegan").ClickAsync();
        await App.ExpectProductsAsync("Mirror Gloss", "Velvet Lipstick");
        await App.Toolbar.ListOption("For parties").ClickAsync();
        await App.ExpectProductsAsync("Velvet Lipstick");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(App.Toolbar.Field("Labels")).ToHaveValueAsync("For parties, Vegan");

        await App.Button("Clear filters").ClickAsync();
        await App.ExpectProductsAsync("Day Cream", "Mirror Gloss", "Velvet Lipstick");
        await Expect(App.Toolbar.Field("Labels")).ToHaveValueAsync("");
    }

    [Fact]
    public async Task Filters_Combined_ShowOnlyProductsThatMatchAllOfThem()
    {
        await AddProductsWithOneMatchAsync();
        await App.OpenAsync("/products");
        await Expect(App.ItemTitles).ToHaveCountAsync(6);

        await App.SearchField.FillAsync("Velvet");
        await App.Toolbar.Option("Owned").ClickAsync();
        await App.Toolbar.ChooseAsync("Brand", "Bloomly");
        await App.Toolbar.ChooseAsync("Category", "Lips");
        await App.Toolbar.ChooseAsync("Usage status", "In use");
        await App.ExpectProductsAsync("Velvet Lipstick");

        await App.Toolbar.ChooseAsync("Category", "All categories");
        await App.ExpectProductsAsync("Velvet Blush", "Velvet Lipstick");
    }

    [Fact]
    public async Task Filters_ThatLeaveSomething_SayHowMuchAndCanBeCleared()
    {
        await AddProductsWithOneMatchAsync();
        await App.OpenAsync("/products");
        await Expect(App.ItemTitles).ToHaveCountAsync(6);
        await Expect(App.Button("Clear filters")).ToBeHiddenAsync();

        await App.SearchField.FillAsync("Velvet Lipstick");
        await App.Toolbar.ChooseAsync("Usage status", "In use");
        var found = await App.ItemTitles.CountAsync();
        await Expect(Page.GetByText($"{found} product{(found == 1 ? "" : "s")}", new PageGetByTextOptions { Exact = true })).ToBeVisibleAsync();
        await App.Button("Clear filters").ClickAsync();

        await Expect(App.ItemTitles).ToHaveCountAsync(6);
        await Expect(App.Toolbar.Field("Usage status")).ToHaveValueAsync("Any usage status");
    }

    [Fact]
    public async Task ClearFilters_WhenNothingMatches_ShowsAllProductsAgain()
    {
        await AddProductsWithOneMatchAsync();
        await App.OpenAsync("/products");
        await Expect(App.ItemTitles).ToHaveCountAsync(6);
        await App.SearchField.FillAsync("Velvet");
        await App.Toolbar.ChooseAsync("Category", "Nails");
        await Expect(App.EmptyState.Root.GetByText("No products match your filters")).ToBeVisibleAsync();

        await App.EmptyState.Button("Clear filters").ClickAsync();

        await Expect(App.ItemTitles).ToHaveCountAsync(6);
        await Expect(App.SearchField).ToHaveValueAsync("");
        await Expect(App.Toolbar.Field("Category")).ToHaveValueAsync("All categories");
    }

    [Fact]
    public async Task Address_WithFilters_ShowsOnlyWhatTheyMatch()
    {
        await AddProductsWithOneMatchAsync();

        await App.OpenAsync("/products?search=velvet&status=Owned&brand=Bloomly&category=Lips&usageStatus=InUse");

        await App.ExpectProductsAsync("Velvet Lipstick");
        await Expect(App.SearchField).ToHaveValueAsync("velvet");
        await Expect(App.Toolbar.Option("Owned")).ToBeCheckedAsync();
        await Expect(App.Toolbar.Field("Brand")).ToHaveValueAsync("Bloomly");
        await Expect(App.Toolbar.Field("Category")).ToHaveValueAsync("Lips");
        await Expect(App.Toolbar.Field("Usage status")).ToHaveValueAsync("In use");
    }

    [Theory]
    [InlineData("?usageStatus=NotTracked", "Velvet Palette")]
    [InlineData("?brand=petalis", "Velvet Gloss")]
    // What is none of the values is ignored.
    [InlineData("?category=Unknown&status=99&search=blush", "Silk Blush", "Velvet Blush")]
    public async Task Address_WithOneFilter_ShowsWhatItMatches(string filters, params string[] expected)
    {
        await AddProductsWithOneMatchAsync();

        await App.OpenAsync($"/products{filters}");

        await App.ExpectProductsAsync(expected);
    }

    [Fact]
    public async Task Address_WithoutFiltersAgain_ShowsAllProducts()
    {
        await AddProductsWithOneMatchAsync();
        await App.OpenAsync("/products?category=Lips&search=lipstick");
        await App.ExpectProductsAsync("Velvet Lipstick");

        await new MenuElement(Page).Link("Products").ClickAsync();

        await Expect(App.ItemTitles).ToHaveCountAsync(6);
        await Expect(App.SearchField).ToHaveValueAsync("");
    }

    /// <summary>Six products, of which the "Velvet Lipstick" differs in one way from each of the others.</summary>
    private async Task AddProductsWithOneMatchAsync()
    {
        var user = await SignInAsync();
        var match = Items.Product("Velvet Lipstick") with { UsageStatus = UsageStatus.InUse };
        await user.AddAsync(match);
        await user.AddAsync(match with { Name = "Velvet Blush", Category = ProductCategory.Cheeks });
        await user.AddAsync(match with { Name = "Velvet Palette", UsageStatus = null });
        await user.AddAsync(match with { Name = "Velvet Gloss", Brand = "Petalis" });
        await user.AddAsync(match with { Name = "Velvet Balm", Status = CollectionStatus.Wishlist });
        await user.AddAsync(match with { Name = "Silk Blush" });
    }
}
