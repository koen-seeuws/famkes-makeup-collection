using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

public sealed class ProductSearchTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Theory]
    [InlineData("velvet")] // Name
    [InlineData("creme rosee")] // Brand, without its accents
    [InlineData("rosewood")] // Shade
    [InlineData("liquid")] // Type
    [InlineData("infinite")] // Line
    [InlineData("purple")] // Colour family
    [InlineData("holiday")] // Edition
    [InlineData("2000000000244")] // Barcode
    [InlineData("cruelty free")] // Label, without its dash
    [InlineData("glossy")] // Finish
    [InlineData("flea market")] // Notes
    public async Task Search_ForAnythingAboutAProduct_FindsIt(string search)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick", "Crème Rosée") with
        {
            Shade = "04 Rosewood",
            Type = "Liquid lipstick",
            Line = "Infinite",
            ColourFamilyKey = await user.GetColourFamilyKeyAsync("Purple"),
            Edition = "Holiday 2026",
            Barcode = "2000000000244",
            LabelKeys = await user.AddLabelsAsync("Cruelty-free"),
            FinishKey = await user.GetFinishKeyAsync("Glossy"),
            Notes = "From the flea market."
        });
        await user.AddAsync(Items.Product("Silk Blush"));
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Silk Blush", "Velvet Lipstick");

        await App.SearchField.FillAsync(search);

        await App.ExpectProductsAsync("Velvet Lipstick");
    }

    [Fact]
    public async Task Search_WithoutAMatch_SaysSo()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");
        await App.ExpectProductsAsync("Velvet Lipstick");

        await App.SearchField.FillAsync("Mascara");

        await Expect(App.EmptyState.Root.GetByText("No products match your filters")).ToBeVisibleAsync();
        await App.ExpectProductsAsync();
    }

    [Fact]
    public async Task Search_Cleared_ShowsAllProductsAgain()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.AddAsync(Items.Product("Silk Blush"));
        await App.OpenAsync("/products");
        await App.SearchField.FillAsync("Silk");
        await App.ExpectProductsAsync("Silk Blush");

        await App.Toolbar.Button("Clear").ClickAsync();

        await App.ExpectProductsAsync("Silk Blush", "Velvet Lipstick");
        await Expect(App.SearchField).ToHaveValueAsync("");
    }

    [Fact]
    public async Task Products_NoneYet_InvitesToAddTheFirstOne()
    {
        await SignInAsync();
        await App.OpenAsync("/products");

        await Expect(App.EmptyState.Root.GetByText("No products here yet")).ToBeVisibleAsync();
        await Expect(App.EmptyState.Root.GetByText("Scan the barcode of your favourite lipstick, or fill it in by hand.")).ToBeVisibleAsync();
        await Expect(App.Button("Add product")).ToBeVisibleAsync();
    }
}
