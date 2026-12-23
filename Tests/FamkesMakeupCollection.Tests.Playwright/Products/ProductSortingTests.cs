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
