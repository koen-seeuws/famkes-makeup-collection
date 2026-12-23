using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Catalog;

/// <summary>Filling in the product form by a barcode or a name that is typed in.</summary>
public sealed class ProductLookupTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task LookUp_AndSave_KeepsEverythingInciApiKnows()
    {
        var user = await SignInAsync();
        await user.AddLabelsAsync("Vegan", "Cruelty-free");
        var form = await OpenFormAsync();

        await form.LookUpAsync(FakeCatalog.LipstickBarcode);
        await form.ExpectFilledInFromAsync("Velvet Kiss Lipstick");
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Kiss Lipstick' added.");
        (await user.GetProductAsync("Velvet Kiss Lipstick")).Should().BeEquivalentTo(new
        {
            Brand = "Bloomly",
            Category = ProductCategory.Lips,
            Type = "Lipstick",
            Labels = new[] { new { Name = "Cruelty-free" }, new { Name = "Vegan" } },
            PeriodAfterOpeningMonths = 18,
            Barcode = FakeCatalog.LipstickBarcode,
            ThumbnailUrl = "https://images.example.com/lipstick.jpg",
            Status = CollectionStatus.Owned
        });
    }

    /// <summary>Of the labels of the catalog, only those the user has are used; the sun protection factor is one of them.</summary>
    [Fact]
    public async Task LookUp_AWellKnownBrandInAnotherSpelling_UsesTheUsualOne()
    {
        var user = await SignInAsync();
        await user.AddLabelsAsync("spf 30", "Vegan");
        var form = await OpenFormAsync();

        await form.LookUpAsync(FakeCatalog.DayCreamBarcode);

        await Expect(form.Field("Brand")).ToHaveValueAsync("L'Oréal Paris");
        await Expect(form.Field("Category")).ToHaveValueAsync("Skincare");
        await Expect(form.Field("Type")).ToHaveValueAsync("Day cream");
        await Expect(form.Field("Period after opening (months)")).ToHaveValueAsync("6");
        await Expect(form.Field("Labels")).ToHaveValueAsync("spf 30");
    }

    [Fact]
    public async Task LookUp_ByPressingEnter_FillsInTheFormWithoutSavingIt()
    {
        var user = await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookupField().FillAsync(FakeCatalog.LipstickBarcode);
        await form.LookupField().PressAsync("Enter");

        await form.ExpectFilledInFromAsync("Velvet Kiss Lipstick");
        await Expect(form.Field("Name")).ToHaveValueAsync("Velvet Kiss Lipstick");
        (await user.GetProductsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task LookUp_WithSpacesAndDashes_LooksUpTheDigits()
    {
        await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync(" 2 000000-000015 ");

        await form.ExpectFilledInFromAsync("Velvet Kiss Lipstick");
        await Expect(form.Field("Barcode")).ToHaveValueAsync(FakeCatalog.LipstickBarcode);
    }

    [Fact]
    public async Task LookUp_OfWhatInciApiDoesNotTell_KeepsWhatWasFilledIn()
    {
        await SignInAsync();
        var form = await OpenFormAsync();
        await form.FillAsync("Name", "Palette");
        await form.FillAsync("Brand", "Bloomly");
        await form.ChooseAsync("Category", "Eyes");
        await form.FillAsync("Shade", "Sunset");

        await form.LookUpAsync(FakeCatalog.MysteryBarcode);

        await Expect(form.Field("Name")).ToHaveValueAsync("Mystery Palette");
        await Expect(form.Field("Brand")).ToHaveValueAsync("Bloomly");
        await Expect(form.Field("Category")).ToHaveValueAsync("Eyes");
        await Expect(form.Field("Shade")).ToHaveValueAsync("Sunset");
    }

    [Fact]
    public async Task LookUp_AnUnknownProduct_LetsTheUserFillItInByHand()
    {
        const string barcode = "2000000000114";
        var user = await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync(barcode);
        await form.ExpectToTellAsync(
            $"INCI API and Open Beauty Facts do not know barcode {barcode} yet, so fill it in by hand. The barcode is already in the form.");
        await form.FillAsync("Name", "Velvet Lipstick");
        await form.FillAsync("Brand", "Bloomly");
        await form.ChooseAsync("Category", "Lips");
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).Barcode.Should().Be(barcode);
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("123456789012345")]
    public async Task LookUp_SomethingElseThanABarcode_SaysWhatIsNeeded(string text)
    {
        await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync(text);

        await form.ExpectToTellAsync($"'{text}' is not a product barcode. Enter the 8 to 14 digits under the stripes.");
        Environment.Catalog.Lookups.Should().NotContain(text);
    }

    [Fact]
    public async Task LookUp_WithoutABarcode_IsNotPossible()
    {
        await SignInAsync();
        var form = await OpenFormAsync();
        await Expect(form.LookUpButton()).ToBeDisabledAsync();

        await form.LookupField().FillAsync(FakeCatalog.LipstickBarcode);
        await Expect(form.LookUpButton()).ToBeEnabledAsync();

        await form.LookupField().FillAsync("");
        await Expect(form.LookUpButton()).ToBeDisabledAsync();
    }

    /// <summary>The form can still be filled in and saved.</summary>
    [Theory]
    [InlineData(FakeCatalog.FailingBarcode, "INCI API has a problem right now. Try again later. You can still enter products by hand.")]
    [InlineData(FakeCatalog.TooManyBarcode, "This month's lookups on INCI API are used up. You can still enter products by hand.")]
    public async Task LookUp_WhenInciApiDoesNotHelp_SaysWhyAndKeepsTheBarcode(string barcode, string explanation)
    {
        var user = await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync(barcode);
        await form.ExpectToTellAsync(explanation);
        await Expect(form.SuggestButton()).ToHaveCountAsync(0);
        await form.FillAsync("Name", "Velvet Lipstick");
        await form.FillAsync("Brand", "Bloomly");
        await form.ChooseAsync("Category", "Lips");
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).Barcode.Should().Be(barcode);
    }

    /// <summary>Only so many lookups can be done in a month.</summary>
    [Fact]
    public async Task LookUp_TheSameProductAgain_DoesNotAskInciApiTwice()
    {
        await SignInAsync();
        var form = await OpenFormAsync();
        // Typing alone looks nothing up.
        await form.LookupField().FillAsync(FakeCatalog.PerfumeBarcode);
        await Expect(form.LookUpButton()).ToBeEnabledAsync();
        Environment.Catalog.Lookups.Should().NotContain(FakeCatalog.PerfumeBarcode);
        await form.LookUpButton().ClickAsync();
        await form.ExpectFilledInFromAsync("Garden at Dusk");

        await SignInAsync("Sofie");
        form = await OpenFormAsync();
        await form.LookUpAsync(FakeCatalog.PerfumeBarcode);
        await form.ExpectFilledInFromAsync("Garden at Dusk");

        Environment.Catalog.Lookups.Should().ContainSingle(barcode => barcode == FakeCatalog.PerfumeBarcode);
    }

    [Fact]
    public async Task LookUp_ForTheWishlist_FillsInTheForm()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/wishlist");
        await App.Button("Wish for a product").ClickAsync();
        var form = App.Dialog("Add product to wishlist");

        await form.LookUpAsync(FakeCatalog.LipstickBarcode);
        await form.ExpectFilledInFromAsync("Velvet Kiss Lipstick");
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Kiss Lipstick")).Status.Should().Be(CollectionStatus.Wishlist);
    }

    [Fact]
    public async Task LookUp_InABrowserWithoutCamera_WorksWithoutOfferingToScan()
    {
        await Page.AddInitScriptAsync("Object.defineProperty(navigator, 'mediaDevices', { value: undefined });");
        await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync(FakeCatalog.LipstickBarcode);

        await form.ExpectFilledInFromAsync("Velvet Kiss Lipstick");
        await Expect(form.Button("Scan barcode")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Form_TellsWhereTheProductsComeFrom()
    {
        await SignInAsync();

        var form = await OpenFormAsync();

        await Expect(form.Root.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Ingredient data powered by INCI API (inciapi.com)" }))
            .ToHaveAttributeAsync("href", "https://inciapi.com");
        await Expect(form.Root.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Product data and pictures by Open Beauty Facts" }))
            .ToHaveAttributeAsync("href", "https://world.openbeautyfacts.org");
        await Expect(form.Root.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "More products by Makeup API" }))
            .ToHaveAttributeAsync("href", "https://makeup-api.herokuapp.com");
    }

    // ---- Choosing from several products ----

    [Fact]
    public async Task Search_ByName_ListsTheProducts_AndFillsInTheChosenOne()
    {
        var user = await SignInAsync();
        await user.AddLabelsAsync("Vegan");
        var form = await OpenFormAsync();

        await form.LookUpAsync("honey balm");
        await form.ExpectToTellAsync("Choose the product to fill in the form with.");
        await Expect(form.Choices()).ToHaveCountAsync(2);
        await Expect(form.Choice("Vanilla").Locator(".catalog-result-details")).ToHaveTextAsync($"Bloomly · 4,8g · {FakeOpenBeautyFacts.LipBalmBarcode}");
        await Expect(form.Field("Name")).ToHaveValueAsync("");
        await form.Choice("Vanilla").ClickAsync();

        await form.ExpectFilledInFromAsync("Honey Dew Lip Balm Vanilla");
        await Expect(form.Choices()).ToHaveCountAsync(0);
        await form.SaveAsync();
        (await user.GetProductAsync("Honey Dew Lip Balm Vanilla")).Should().BeEquivalentTo(new
        {
            Brand = "Bloomly",
            Category = ProductCategory.Lips,
            Type = "Lip balm",
            Size = "4,8g",
            Labels = new[] { new { Name = "Vegan" } },
            PeriodAfterOpeningMonths = 12,
            Barcode = FakeOpenBeautyFacts.LipBalmBarcode,
            ThumbnailUrl = "https://images.example.com/lip-balm.400.jpg"
        });
    }

    /// <summary>The one product that is found doesn't have to be the one that was meant.</summary>
    [Fact]
    public async Task Search_ByName_WithOneResult_StillAsks()
    {
        await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync("honey cherry");

        await Expect(form.Choices()).ToHaveCountAsync(1);
        await Expect(form.Field("Name")).ToHaveValueAsync("");
    }

    [Fact]
    public async Task Search_ByName_OnMakeupApi_FillsInTheChosenProduct()
    {
        var user = await SignInAsync();
        await user.AddLabelsAsync("Vegan");
        var form = await OpenFormAsync();

        await form.LookUpAsync("bloomly marble");
        await Expect(form.Choices()).ToHaveCountAsync(1);
        await form.Choice("Marble Haze").ClickAsync();

        await form.ExpectFilledInFromAsync("Marble Haze Lip Lacquer Coral");
        await form.SaveAsync();
        (await user.GetProductAsync("Marble Haze Lip Lacquer Coral")).Should().BeEquivalentTo(new
        {
            Brand = "Bloomly",
            Category = ProductCategory.Lips,
            Type = "Lip gloss",
            Labels = new[] { new { Name = "Vegan" } },
            Barcode = (string?)null,
            ThumbnailUrl = "https://images.example.com/marble-haze.png"
        });
    }

    [Fact]
    public async Task Search_ByName_OfWhatBothCatalogsHave_TellsWhichOneEachProductIsFrom()
    {
        await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync("honey dew");

        await Expect(form.Choices()).ToHaveCountAsync(3);
        await Expect(form.Choice("Vanilla")).ToContainTextAsync("Open Beauty Facts");
        await Expect(form.Choice("Tinted Lipstick").Locator(".catalog-result-details")).ToHaveTextAsync("Bloomly · Makeup API");
    }

    [Fact]
    public async Task Search_ByName_WhenOneCatalogFails_StillListsTheProductsOfTheOther()
    {
        await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync(FakeMakeupApi.WordsThatFailElsewhere);

        await form.ExpectToTellAsync("Choose the product to fill in the form with.");
        await Expect(form.Choices()).ToHaveCountAsync(1);
        await Expect(form.Choice("Stormy Waterproof Liner")).ToBeVisibleAsync();
    }

    /// <summary>INCI API can't be searched by name, and every question counts towards its monthly limit.</summary>
    [Fact]
    public async Task Search_ByName_DoesNotAskInciApi()
    {
        await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync(" nothing like it ");

        await form.ExpectToTellAsync("Nothing found for 'nothing like it'. Try fewer or other words, or fill in the form by hand.");
        Environment.OpenBeautyFacts.Searches.Should().Contain("nothing like it");
        Environment.Catalog.Lookups.Should().NotContain(lookup => lookup.Contains("nothing"));
    }

    [Fact]
    public async Task Search_ByName_WhenOpenBeautyFactsDoesNotHelp_SaysWhy()
    {
        await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync(FakeOpenBeautyFacts.FailingWords);

        await form.ExpectToTellAsync("Open Beauty Facts has a problem right now. Try again later. You can still enter products by hand.");
    }

    [Fact]
    public async Task LookUp_ABarcodeThatOnlyOpenBeautyFactsKnows_FillsInTheForm()
    {
        await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync(FakeOpenBeautyFacts.LipBalmBarcode);

        await form.ExpectFilledInFromAsync("Honey Dew Lip Balm Vanilla");
        await Expect(form.Field("Size")).ToHaveValueAsync("4,8g");
        await Expect(form.SuggestButton()).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task LookUp_ABarcodeThatBothKnow_LetsTheUserChoose()
    {
        await SignInAsync();
        var form = await OpenFormAsync();

        await form.LookUpAsync(FakeCatalog.PowderBarcode);
        await form.ExpectToTellAsync("More than one catalog knows this barcode. Choose what to fill in the form with.");
        await Expect(form.Choices()).ToHaveCountAsync(2);
        await Expect(form.Choice("Cloud Veil Loose Powder")).ToContainTextAsync("Open Beauty Facts");
        await Expect(form.Choice("Cloud Veil Setting Powder")).ToContainTextAsync("INCI API");
        await form.Choice("Cloud Veil Setting Powder").PressAsync("Enter");

        await form.ExpectFilledInFromAsync("Cloud Veil Setting Powder");
        await Expect(form.Field("Name")).ToHaveValueAsync("Cloud Veil Setting Powder");
        await Expect(form.Field("Barcode")).ToHaveValueAsync(FakeCatalog.PowderBarcode);
    }

    private Task<DialogElement> OpenFormAsync() => App.OpenAddFormAsync("/products", "Add product");
}
