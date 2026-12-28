using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

public sealed class DuplicateProductTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task Duplicate_KeepsEverything()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with
        {
            Type = "Liquid lipstick",
            Line = "Velvet",
            ColourFamilyKey = await user.GetColourFamilyKeyAsync("Red"),
            Shade = "04 Rosewood",
            FinishKey = await user.GetFinishKeyAsync("Matte"),
            Edition = "Holiday 2026",
            Size = "3.5 g",
            LabelKeys = await user.AddLabelsAsync("Vegan", "Refillable"),
            Barcode = "2000000000213",
            Quantity = 2,
            UsageStatus = UsageStatus.InUse,
            OpenedOn = new DateOnly(2024, 3, 9),
            PeriodAfterOpeningMonths = 12,
            ExpiresOn = new DateOnly(2026, 3, 9),
            PurchaseDate = new DateOnly(2024, 3, 8),
            RetailPrice = 49.95m,
            PurchasePrice = 39.95m,
            PurchaseOrigin = PurchaseOrigin.Secondhand,
            Notes = "From the flea market.",
            ThumbnailUrl = "https://pictures.example.com/lipstick.jpg"
        });
        var original = await user.GetProductAsync("Velvet Lipstick");
        await App.OpenAsync("/products");

        var form = await App.OpenDuplicateFormAsync("Velvet Lipstick", "product");
        await Expect(form.Field("Name")).ToHaveValueAsync("Velvet Lipstick");
        await form.FillAsync("Name", "Velvet Lipstick Mini");
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick Mini' added.");
        await App.ExpectProductsAsync("Velvet Lipstick", "Velvet Lipstick Mini");
        (await user.GetProductAsync("Velvet Lipstick Mini")).Should()
            .BeEquivalentTo(original, options => options.Excluding(p => p.Key).Excluding(p => p.Name)
                // Its own, once items know when they were added.
                .Excluding(member => member.Path == "AddedAt"));
        (await user.GetProductAsync("Velvet Lipstick")).Should().BeEquivalentTo(original);
    }

    [Fact]
    public async Task Duplicate_SavedAsItIs_AddsTheSameProductAgain()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");

        var form = await App.OpenDuplicateFormAsync("Velvet Lipstick", "product");
        await form.SaveAsync();

        await App.ExpectProductsAsync("Velvet Lipstick", "Velvet Lipstick");
        (await user.GetProductsAsync()).Select(p => p.Key).Should().OnlyHaveUniqueItems().And.HaveCount(2);
    }

    [Fact]
    public async Task Duplicate_Cancelled_AddsNothing()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        var original = await user.GetProductAsync("Velvet Lipstick");
        await App.OpenAsync("/products");

        var form = await App.OpenDuplicateFormAsync("Velvet Lipstick", "product");
        await form.FillAsync("Name", "Silk Blush");
        await form.ConfirmAsync("Cancel");

        // The details open with what is stored, not with what was typed in the form of the copy.
        await Expect((await App.OpenDetailsAsync("Velvet Lipstick")).Detail("Category")).ToHaveTextAsync("Lips");
        await App.ExpectProductsAsync("Velvet Lipstick");
        (await user.GetProductsAsync()).Should().ContainSingle().Which.Should().BeEquivalentTo(original);
    }

    [Fact]
    public async Task Duplicate_IsNotOfferedInAForm()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");

        var form = await App.OpenEditFormAsync("Velvet Lipstick");
        await Expect(form.Button("Save")).ToBeVisibleAsync();
        await Expect(form.Button("Duplicate")).ToHaveCountAsync(0);
        await form.ConfirmAsync("Cancel");

        form = await App.OpenDuplicateFormAsync("Velvet Lipstick", "product");
        await Expect(form.Button("Save")).ToBeVisibleAsync();
        await Expect(form.Button("Duplicate")).ToHaveCountAsync(0);
    }
}
