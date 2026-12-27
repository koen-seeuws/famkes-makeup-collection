using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

public sealed class EditProductTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task Edit_ChangesTheProduct()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstik"), TestPictures.Green);
        await App.OpenAsync("/products");
        await Expect(App.Item("Velvet Lipstik").Picture).ToBeVisibleAsync();

        var form = await App.OpenEditFormAsync("Velvet Lipstik");
        await form.FillAsync("Name", "Velvet Lipstick");
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick' updated.");
        await App.ExpectProductsAsync("Velvet Lipstick");
        (await user.GetProductsAsync()).Should().ContainSingle().Which.PictureKeys.Should().ContainSingle();
    }

    [Fact]
    public async Task Edit_ClearingWhatIsOptional_ForgetsIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with
        {
            Type = "Lipstick",
            Line = "Velvet",
            ColourFamilyKey = await user.GetColourFamilyKeyAsync("Red"),
            Shade = "04 Rosewood",
            FinishKey = await user.GetFinishKeyAsync("Matte"),
            Edition = "Holiday 2026",
            Size = "3.5 g",
            Barcode = "2000000000213",
            LabelKeys = await user.AddLabelsAsync("Vegan"),
            UsageStatus = UsageStatus.InUse,
            OpenedOn = new DateOnly(2024, 3, 9),
            PeriodAfterOpeningMonths = 12,
            ExpiresOn = new DateOnly(2026, 3, 9),
            PurchaseDate = new DateOnly(2024, 3, 9),
            RetailPrice = 49.95m,
            PurchasePrice = 39.95m,
            PurchaseOrigin = PurchaseOrigin.Secondhand,
            Notes = "From the flea market."
        });
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Velvet Lipstick");

        foreach (var field in new[] { "Line", "Shade", "Edition", "Size", "Barcode", "Retail price", "Price paid", "Notes" })
            await form.FillAsync(field, "");
        // Before the usage status: without one, nothing is asked about opening the product.
        foreach (var field in new[] { "Type", "Colour family", "Finish", "Labels", "Opened on", "Period after opening (months)", "Expires on", "Usage status", "Purchase date" })
            await form.ClearAsync(field);
        await form.Option("Secondhand").ClickAsync();
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).Should().BeEquivalentTo(new
        {
            Type = (string?)null,
            Line = (string?)null,
            ColourFamily = (object?)null,
            Shade = (string?)null,
            Finish = (object?)null,
            Edition = (string?)null,
            Size = (string?)null,
            Barcode = (string?)null,
            Labels = Array.Empty<object>(),
            UsageStatus = (UsageStatus?)null,
            OpenedOn = (DateOnly?)null,
            PeriodAfterOpeningMonths = (int?)null,
            ExpiresOn = (DateOnly?)null,
            PurchaseDate = (DateOnly?)null,
            RetailPrice = (decimal?)null,
            PurchasePrice = (decimal?)null,
            PurchaseOrigin = (PurchaseOrigin?)null,
            Notes = (string?)null
        });
    }

    [Fact]
    public async Task Edit_Cancelled_ChangesNothing()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Velvet Lipstick");

        await form.FillAsync("Name", "Silk Blush");
        await form.ConfirmAsync("Cancel");

        await App.ExpectProductsAsync("Velvet Lipstick");
        (await user.GetProductsAsync()).Select(p => p.Name).Should().Equal("Velvet Lipstick");
    }

    [Fact]
    public async Task Edit_RemovingALabel_KeepsTheOthers()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { LabelKeys = await user.AddLabelsAsync("Vegan", "Waterproof") });
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Velvet Lipstick");

        await Expect(form.Field("Labels")).ToHaveValueAsync("Vegan, Waterproof");
        await form.ToggleAsync("Labels", ["Vegan"], chosen: "Waterproof");
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).Labels.Select(label => label.Name).Should().Equal("Waterproof");
    }

    [Fact]
    public async Task Edit_BrandInOtherSpelling_UsesTheUsualOne()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Velvet Lipstick");

        await form.FillAsync("Brand", "loreal paris");
        await form.SaveAsync();

        await Expect(App.Item("Velvet Lipstick").Subtitle).ToHaveTextAsync("L'Oréal Paris");
    }

    [Fact]
    public async Task Add_WithABrandOfTheCollectionInOtherSpelling_UsesTheOneOfTheCollection()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Silk Blush", "BLOOMLY", ProductCategory.Cheeks));
        await App.OpenAsync("/products");
        // The form only knows the brands of products that are loaded.
        await Expect(App.Item("Silk Blush").Root).ToBeVisibleAsync();

        await App.Button("Add product").ClickAsync();
        var form = App.Dialog("Add product");
        await form.FillAsync("Name", "Velvet Lipstick");
        await form.FillAsync("Brand", "bloomly");
        await form.ChooseAsync("Category", "Lips");
        await form.SaveAsync();

        await Expect(App.Item("Velvet Lipstick").Subtitle).ToHaveTextAsync("BLOOMLY");
    }

    /// <summary>Somebody who only changes the casing means that.</summary>
    [Fact]
    public async Task Edit_OnlyTheSpellingOfTheBrand_ChangesIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick", "BLOOMLY"));
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Velvet Lipstick");

        await form.FillAsync("Brand", "Bloomly");
        await form.SaveAsync();

        await Expect(App.Item("Velvet Lipstick").Subtitle).ToHaveTextAsync("Bloomly");
    }

    [Fact]
    public async Task Edit_WhenTheServerCantBeReached_KeepsTheFormToTryAgain()
    {
        const string saving = "**/api/products/*";
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Velvet Lipstick");
        await form.FillAsync("Notes", "Still typing.");

        await Page.RouteAsync(saving, route => route.AbortAsync());
        await form.Button("Save").ClickAsync();
        await App.ExpectMessageAsync("'Velvet Lipstick' is not saved: ");
        await Expect(form.Field("Notes")).ToHaveValueAsync("Still typing.");

        await Page.UnrouteAsync(saving);
        await form.SaveAsync();
        (await user.GetProductAsync("Velvet Lipstick")).Notes.Should().Be("Still typing.");
    }

    [Fact]
    public async Task Edit_ProductThatWasDeletedMeanwhile_SaysItNoLongerExists()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.AddAsync(Items.Product("Silk Blush"));
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Velvet Lipstick");
        await user.DeleteProductAsync("Velvet Lipstick");

        await form.FillAsync("Notes", "Still typing.");
        await form.Button("Save").ClickAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick' can't be saved: it no longer exists.");
        await Expect(form.Field("Notes")).ToHaveValueAsync("Still typing.");
        await App.ExpectProductsAsync("Silk Blush");
    }

    [Fact]
    public async Task Delete_Confirmed_RemovesTheProduct()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");

        await App.Item("Velvet Lipstick").DeleteButton.ClickAsync();
        await App.Dialog("Delete").ConfirmAsync("Delete");

        await App.ExpectMessageAsync("'Velvet Lipstick' deleted.");
        await Expect(App.ItemTitles).ToHaveCountAsync(0);
        (await user.GetProductsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_ProductThatWasDeletedMeanwhile_SaysItNoLongerExists()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.AddAsync(Items.Product("Silk Blush"));
        await App.OpenAsync("/products");
        await App.Item("Velvet Lipstick").DeleteButton.ClickAsync();
        await user.DeleteProductAsync("Velvet Lipstick");

        await App.Dialog("Delete").ConfirmAsync("Delete");

        await App.ExpectMessageAsync("That product no longer exists.");
        await App.ExpectProductsAsync("Silk Blush");
    }
}
