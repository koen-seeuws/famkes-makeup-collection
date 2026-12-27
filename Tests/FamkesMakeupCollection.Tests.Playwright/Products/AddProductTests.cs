using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

public sealed class AddProductTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task AddProduct_WithNameBrandAndCategory_AppearsInTheCollection()
    {
        await SignInAsync();
        var dialog = await OpenFormAsync();

        await dialog.FillAsync("Name", "Velvet Lipstick");
        await dialog.FillAsync("Brand", "Bloomly");
        await dialog.ChooseAsync("Category", "Lips");
        await dialog.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick' added.");
        await Expect(App.Item("Velvet Lipstick").Subtitle).ToHaveTextAsync("Bloomly");
        await Expect(App.Item("Velvet Lipstick").Tags).ToHaveTextAsync(["Lips", "In use"]);
    }

    [Fact]
    public async Task AddProduct_ThatIsStillNew_CanBeUnopened()
    {
        var user = await SignInAsync();
        var dialog = await OpenFormAsync();
        await Expect(dialog.Field("Usage status")).ToHaveValueAsync("In use");

        await dialog.FillAsync("Name", "Velvet Lipstick");
        await dialog.FillAsync("Brand", "Bloomly");
        await dialog.ChooseAsync("Category", "Lips");
        await dialog.ChooseAsync("Usage status", "Unopened");
        await dialog.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).UsageStatus.Should().Be(UsageStatus.Unopened);
    }

    [Fact]
    public async Task AddProduct_WithNothingFilledIn_SaysWhatIsMissing()
    {
        var user = await SignInAsync();
        var dialog = await OpenFormAsync();

        await dialog.Button("Save").ClickAsync();

        foreach (var message in new[] { "Enter a name.", "Enter a brand.", "Choose a category." })
            await Expect(dialog.Root.GetByText(message)).ToBeVisibleAsync();
        (await user.GetProductsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task AddProduct_WithEverythingFilledIn_KeepsEverything()
    {
        var user = await SignInAsync();
        await user.AddLabelsAsync("Vegan", "Refillable", "Smells like roses");
        var dialog = await OpenFormAsync();
        var firstOfTheMonth = DateOnly.FromDateTime(DateTime.Today.AddDays(1 - DateTime.Today.Day));

        await dialog.FillAsync("Name", "Velvet Lipstick");
        await dialog.FillAsync("Brand", "Bloomly");
        await dialog.ChooseAsync("Category", "Lips");
        await dialog.FillAsync("Type", "Liquid lipstick");
        await dialog.FillAsync("Line", "Velvet");
        await dialog.ChooseAsync("Colour family", "Red");
        await dialog.FillAsync("Shade", "04 Rosewood");
        await dialog.ChooseAsync("Finish", "Matte");
        await dialog.FillAsync("Edition", "Holiday 2026");
        await dialog.FillAsync("Quantity", "2");
        await dialog.FillAsync("Size", "3.5 g");
        await dialog.FillAsync("Barcode", "2000000 000206");
        await dialog.ToggleAsync("Labels", ["Vegan", "Smells like roses"], chosen: "Smells like roses, Vegan");
        await dialog.ChooseAsync("Usage status", "In use");
        await dialog.PickDayAsync("Opened on", 1);
        await dialog.FillAsync("Period after opening (months)", "12");
        await dialog.PickDayAsync("Expires on", 28);
        await dialog.PickDayAsync("Purchase date", 1);
        await dialog.FillAsync("Retail price", "32,50");
        await dialog.FillAsync("Price paid", "24.99");
        await dialog.Option("Gift").ClickAsync();
        await dialog.FillAsync("Notes", "For special occasions.");
        await dialog.SaveAsync();

        var expiresOn = firstOfTheMonth.AddDays(27);
        (await user.GetProductAsync("Velvet Lipstick")).Should().BeEquivalentTo(new
        {
            Brand = "Bloomly",
            Category = ProductCategory.Lips,
            Type = "Liquid lipstick",
            Line = "Velvet",
            ColourFamily = new { Name = "Red" },
            Shade = "04 Rosewood",
            Finish = new { Name = "Matte" },
            Edition = "Holiday 2026",
            Quantity = 2,
            Size = "3.5 g",
            Barcode = "2000000000206",
            Labels = new[] { new { Name = "Smells like roses" }, new { Name = "Vegan" } },
            Status = CollectionStatus.Owned,
            UsageStatus = UsageStatus.InUse,
            OpenedOn = firstOfTheMonth,
            PeriodAfterOpeningMonths = 12,
            ExpiresOn = expiresOn,
            UseBy = expiresOn,
            PurchaseDate = firstOfTheMonth,
            RetailPrice = 32.50m,
            PurchasePrice = 24.99m,
            PurchaseOrigin = PurchaseOrigin.Gift,
            Notes = "For special occasions."
        });
    }

    [Fact]
    public async Task AddProduct_Cancelled_AddsNothing()
    {
        var user = await SignInAsync();
        var dialog = await OpenFormAsync();

        await dialog.FillAsync("Name", "Velvet Lipstick");
        await dialog.ConfirmAsync("Cancel");

        (await user.GetProductsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task AddProduct_OfAWellKnownType_FillsInItsCategory()
    {
        await SignInAsync();
        var dialog = await OpenFormAsync();

        await dialog.FillAsync("Type", "Mascara");

        await Expect(dialog.Field("Category")).ToHaveValueAsync("Eyes");
    }

    [Fact]
    public async Task AddProduct_OfAWellKnownType_KeepsTheCategoryThatWasChosen()
    {
        await SignInAsync();
        var dialog = await OpenFormAsync();

        await dialog.ChooseAsync("Category", "Other");
        await dialog.FillAsync("Type", "Mascara");

        await Expect(dialog.Field("Type")).ToHaveValueAsync("Mascara");
        await Expect(dialog.Field("Category")).ToHaveValueAsync("Other");
    }

    private Task<DialogElement> OpenFormAsync() => App.OpenAddFormAsync("/products", "Add product");
}
