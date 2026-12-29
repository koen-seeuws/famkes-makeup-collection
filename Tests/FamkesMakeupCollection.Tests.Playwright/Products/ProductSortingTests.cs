using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

public sealed class ProductSortingTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Theory]
    // Within a brand the names decide.
    [InlineData("Brand", "Cloud Cream", "airy Powder", "Dew Mist", "Brow Wax")]
    // Unknown comes last.
    [InlineData("Recently bought", "Dew Mist", "airy Powder", "Brow Wax", "Cloud Cream")]
    [InlineData("Recently added", "airy Powder", "Dew Mist", "Cloud Cream", "Brow Wax")]
    // Free comes before unknown.
    [InlineData("Price", "airy Powder", "Brow Wax", "Dew Mist", "Cloud Cream")]
    // Of a finished product it no longer matters how long it keeps.
    [InlineData("Use by", "Cloud Cream", "Brow Wax", "airy Powder", "Dew Mist")]
    public async Task SortBy_PutsTheProductsInThatOrder(string sort, params string[] expected)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Brow Wax", "Petalis") with
        {
            PurchaseDate = new DateOnly(2020, 1, 15),
            PurchasePrice = 10,
            ExpiresOn = new DateOnly(2030, 1, 1)
        });
        await user.AddAsync(Items.Product("Cloud Cream", "Aurelle") with
        {
            UsageStatus = UsageStatus.InUse,
            OpenedOn = new DateOnly(2024, 1, 1),
            PeriodAfterOpeningMonths = 12
        });
        await user.AddAsync(Items.Product("Dew Mist", "Bloomly") with
        {
            PurchaseDate = new DateOnly(2024, 2, 3),
            PurchasePrice = 0,
            UsageStatus = UsageStatus.Finished,
            ExpiresOn = new DateOnly(2021, 1, 1)
        });
        await user.AddAsync(Items.Product("airy Powder", "Bloomly") with
        {
            PurchaseDate = new DateOnly(2022, 6, 7),
            PurchasePrice = 50
        });
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("airy Powder", "Brow Wax", "Cloud Cream", "Dew Mist");

        await App.SortByAsync(sort);

        await App.ExpectProductsAsync(expected);
    }

    [Fact]
    public async Task SortBy_RecentlyAdded_PutsWhatHasNoDateLast()
    {
        var user = await SignInAsync();
        foreach (var name in new[] { "Cloud Cream", "Brow Wax", "Dew Mist", "Fig Balm", "Glow Oil", "Ink Liner" })
            await user.AddAsync(Items.Product(name));
        // From before the app kept track of it: only the order is known.
        await user.SetAddedAtAsync("Cloud Cream", null);
        await user.SetAddedAtAsync("Brow Wax", null);
        // The date decides, and at the same moment the order in which they were added.
        await user.SetAddedAtAsync("Dew Mist", new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc));
        await user.SetAddedAtAsync("Fig Balm", new DateTime(2026, 12, 23, 22, 30, 0, DateTimeKind.Utc));
        await user.SetAddedAtAsync("Glow Oil", new DateTime(2026, 12, 23, 22, 30, 0, DateTimeKind.Utc));
        await user.SetAddedAtAsync("Ink Liner", new DateTime(2026, 12, 23, 22, 29, 59, DateTimeKind.Utc));
        await App.OpenAsync("/products");

        await App.SortByAsync("Recently added");

        await App.ExpectProductsAsync("Dew Mist", "Glow Oil", "Fig Balm", "Ink Liner", "Brow Wax", "Cloud Cream");
    }

    [Theory]
    [InlineData("Name")]
    [InlineData("Recently bought")]
    [InlineData("Price")]
    [InlineData("Use by")]
    public async Task SortBy_SameNameOfSeveralBrands_PutsTheBrandsInOrder(string sort)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Lip Balm", "Bloomly"));
        await user.AddAsync(Items.Product("Lip Balm", "Petalis"));
        await user.AddAsync(Items.Product("Lip Balm", "Aurelle"));
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Lip Balm", "Lip Balm", "Lip Balm");

        if (sort != "Name")
            await App.SortByAsync(sort);

        await Expect(App.Item("Lip Balm").Subtitle).ToHaveTextAsync(["Aurelle", "Bloomly", "Petalis"]);
    }

    [Fact]
    public async Task SortBy_Name_IsHowThePageStarts_WhateverTheCasing()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Cloud Cream"));
        await user.AddAsync(Items.Product("airy Powder"));
        await user.AddAsync(Items.Product("Brow Wax"));
        await App.OpenAsync("/products");

        await App.ExpectProductsAsync("airy Powder", "Brow Wax", "Cloud Cream");
        await Expect(App.Toolbar.Field("Sort by")).ToHaveValueAsync("Name");
    }

    [Fact]
    public async Task GroupByCategory_PutsProductsBelowTheirCategory_WithHowManyThereAre()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Berry Lipstick"));
        await user.AddAsync(Items.Product("Mirror Gloss"));
        await user.AddAsync(Items.Product("Silk Foundation", category: ProductCategory.Face));
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Berry Lipstick", "Mirror Gloss", "Silk Foundation");
        await Expect(App.GroupTitles).ToHaveCountAsync(0);

        await App.GroupByCategorySwitch().ClickAsync();

        await Expect(App.GroupTitles).ToHaveTextAsync(["Face 1", "Lips 2"]);
        await App.ExpectProductsAsync("Silk Foundation", "Berry Lipstick", "Mirror Gloss");
    }
}
