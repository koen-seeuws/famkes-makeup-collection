using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

/// <summary>The read-only details, which leave out what is not known or does not apply, e.g. the purchase of a wished product.</summary>
public sealed class ProductDetailsTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task Details_OfAnOwnedProduct_ShowWhatWasFilledIn()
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
            Barcode = "2000000000220",
            LabelKeys = await user.AddLabelsAsync("Vegan", "Waterproof"),
            UsageStatus = UsageStatus.InUse,
            OpenedOn = new DateOnly(2024, 4, 9),
            PeriodAfterOpeningMonths = 12,
            ExpiresOn = new DateOnly(2026, 3, 9),
            PurchaseDate = new DateOnly(2024, 3, 9),
            RetailPrice = 49.95m,
            PurchasePrice = 39.95m,
            PurchaseOrigin = PurchaseOrigin.Gift,
            Notes = "From the flea market."
        });
        await App.OpenAsync("/products");

        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Status).ToHaveTextAsync("Owned");
        foreach (var (label, value) in new Dictionary<string, string>
                 {
                     ["Brand"] = "Bloomly",
                     ["Category"] = "Lips",
                     ["Type"] = "Lipstick",
                     ["Line"] = "Velvet",
                     ["Colour family"] = "Red",
                     ["Shade"] = "04 Rosewood",
                     ["Finish"] = "Matte",
                     ["Edition"] = "Holiday 2026",
                     ["Quantity"] = "1",
                     ["Size"] = "3.5 g",
                     ["Barcode"] = "2000000000220",
                     ["Usage status"] = "In use",
                     ["Opened on"] = "09/04/2024",
                     ["Period after opening"] = "12 months",
                     ["Expires on"] = "09/03/2026",
                     ["Purchased"] = "09/03/2024",
                     ["Retail price"] = "49,95 €",
                     ["Price paid"] = "39,95 €",
                     ["Origin"] = "Gift"
                 })
            await Expect(details.Detail(label)).ToHaveTextAsync(value);
        await Expect(details.Detail("Labels").Locator(".item-tag")).ToHaveTextAsync(["Vegan", "Waterproof"]);
        await Expect(details.Detail("Best used by")).ToContainTextAsync("09/04/2025");
        await Expect(details.Detail("Best used by")).ToContainTextAsync("Past its best");
        await Expect(details.Root.GetByText("From the flea market.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Details_OfAPlainProduct_LeaveOutWhatIsNotKnown()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");

        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Detail("Usage status")).ToHaveTextAsync("Not tracked");
        foreach (var label in new[] { "Purchased", "Price paid", "Origin" })
            await Expect(details.Detail(label)).ToHaveTextAsync("Unknown");
        await ExpectWithoutAsync(details.Detail, "Type", "Line", "Colour family", "Shade", "Finish", "Edition", "Size", "Barcode", "Labels",
            "Opened on", "Period after opening", "Expires on", "Best used by");
    }

    [Theory]
    [InlineData("Europe/Brussels", "24/12/2026")]
    [InlineData("America/New_York", "23/12/2026")]
    public async Task Details_ShowOnWhichDayItWasAdded_WhereTheUserIs(string timeZone, string day)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.SetAddedAtAsync("Velvet Lipstick", new DateTime(2026, 12, 23, 23, 30, 0, DateTimeKind.Utc));
        var browser = await Context.NewCDPSessionAsync(Page);
        await browser.SendAsync("Emulation.setTimezoneOverride", new Dictionary<string, object> { ["timezoneId"] = timeZone });
        await App.OpenAsync("/products");

        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Detail("Added on")).ToHaveTextAsync(day);
    }

    [Fact]
    public async Task Details_OfAProductFromBeforeTheDateWasKept_SayNothingAboutIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.SetAddedAtAsync("Velvet Lipstick", null);
        await App.OpenAsync("/products");

        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Detail("Purchased")).ToBeVisibleAsync();
        await ExpectWithoutAsync(details.Detail, "Added on");
    }

    [Fact]
    public async Task Details_OfSeveralProducts_ShowThePriceOfAllTogether()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Quantity = 3, RetailPrice = 60, PurchasePrice = 45 });
        await App.OpenAsync("/products");

        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Detail("Quantity")).ToHaveTextAsync("3");
        await Expect(details.Detail("Retail price (all together)")).ToHaveTextAsync("60,00 €");
        await Expect(details.Detail("Price paid (all together)")).ToHaveTextAsync("45,00 €");
        await Expect(details.Detail("Saved")).ToHaveTextAsync("15,00 € (25%)");
    }

    [Fact]
    public async Task Details_OfAWishedProduct_ShowWhatItNormallyCosts()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Status = CollectionStatus.Wishlist, RetailPrice = 49.95m });
        await App.OpenAsync("/products");

        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Detail("Retail price")).ToHaveTextAsync("49,95 €");
        await ExpectWithoutAsync(details.Detail, "Price paid", "Saved");
    }

    [Theory]
    [InlineData(20, PurchaseOrigin.New)]
    [InlineData(25, PurchaseOrigin.New)]
    [InlineData(0, PurchaseOrigin.Gift)]
    public async Task Details_OfAProductThatWasNoBargain_DoNotSayWhatWasSaved(int paid, PurchaseOrigin origin)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { RetailPrice = 20, PurchasePrice = paid, PurchaseOrigin = origin });
        await App.OpenAsync("/products");

        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Detail("Retail price")).ToHaveTextAsync("20,00 €");
        await ExpectWithoutAsync(details.Detail, "Saved");
    }

    [Fact]
    public async Task Details_OfAWishedProduct_SayNothingAboutUsingOrBuyingIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Status = CollectionStatus.Wishlist, PeriodAfterOpeningMonths = 1 });
        await App.OpenAsync("/products");

        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Status).ToHaveTextAsync("Wishlist");
        await Expect(details.Detail("Period after opening")).ToHaveTextAsync("1 month");
        await ExpectWithoutAsync(details.Detail, "Usage status", "Opened on", "Expires on", "Best used by", "Purchased", "Retail price", "Price paid", "Saved", "Origin");
    }

    [Fact]
    public async Task Details_OfAFinishedProduct_NoLongerWarnThatItIsPastItsBest()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with
        {
            UsageStatus = UsageStatus.Finished,
            ExpiresOn = new DateOnly(2024, 3, 9)
        });
        await App.OpenAsync("/products");

        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Detail("Usage status")).ToHaveTextAsync("Finished");
        await Expect(details.Detail("Opened on")).ToHaveTextAsync("Unknown");
        await Expect(details.Detail("Best used by")).ToHaveTextAsync("09/03/2024");
    }

    [Fact]
    public async Task Details_OfAProductToUseSoon_SaySo()
    {
        var useBy = DateOnly.FromDateTime(DateTime.Today).AddDays(20);
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { ExpiresOn = useBy });
        await App.OpenAsync("/products");

        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Detail("Best used by")).ToContainTextAsync($"{useBy:dd/MM/yyyy}");
        await Expect(details.Detail("Best used by")).ToContainTextAsync("Use it soon");
    }

    private static async Task ExpectWithoutAsync(Func<string, ILocator> detail, params string[] labels)
    {
        foreach (var label in labels)
            await Expect(detail(label)).ToHaveCountAsync(0);
    }
}
