using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

/// <summary>What the form asks about using a product depends on whether it is owned, and whether it was opened.</summary>
public sealed class ProductUseTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private static readonly AddProductRequest OpenedMascara = Items.Product("Lash Drama", category: ProductCategory.Eyes) with
    {
        UsageStatus = UsageStatus.InUse,
        OpenedOn = new DateOnly(2024, 4, 9),
        PeriodAfterOpeningMonths = 6
    };

    [Fact]
    public async Task UsageStatus_InUse_AsksWhenItWasOpened()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Lash Drama") with { UsageStatus = UsageStatus.Unopened });
        var today = DateOnly.FromDateTime(DateTime.Today);
        var form = await OpenFormAsync("Lash Drama");
        await Expect(form.Field("Usage status")).ToHaveValueAsync("Unopened");
        await Expect(form.Field("Opened on")).ToBeHiddenAsync();

        await form.ChooseAsync("Usage status", "In use");
        await form.PickDayAsync("Opened on", today.Day);
        await form.SaveAsync();

        (await user.GetProductAsync("Lash Drama")).Should().BeEquivalentTo(new { UsageStatus = UsageStatus.InUse, OpenedOn = today });
    }

    [Fact]
    public async Task UsageStatus_UnopenedAgain_ForgetsWhenItWasOpened()
    {
        var user = await SignInAsync();
        await user.AddAsync(OpenedMascara);
        var form = await OpenFormAsync(OpenedMascara.Name);
        await Expect(form.Field("Opened on")).ToHaveValueAsync("09/04/2024");

        await form.ChooseAsync("Usage status", "Unopened");
        await Expect(form.Field("Opened on")).ToBeHiddenAsync();
        await form.SaveAsync();

        (await user.GetProductAsync(OpenedMascara.Name)).Should().BeEquivalentTo(new
        {
            UsageStatus = UsageStatus.Unopened,
            OpenedOn = (DateOnly?)null,
            PeriodAfterOpeningMonths = 6,
            UseBy = (DateOnly?)null
        });
    }

    [Theory]
    [InlineData("Finished", UsageStatus.Finished)]
    [InlineData("Decluttered", UsageStatus.Decluttered)]
    public async Task UsageStatus_NoLongerUsed_KeepsWhenItWasOpened(string name, UsageStatus usageStatus)
    {
        var user = await SignInAsync();
        await user.AddAsync(OpenedMascara);
        var form = await OpenFormAsync(OpenedMascara.Name);

        await form.ChooseAsync("Usage status", name);
        await Expect(form.Field("Opened on")).ToHaveValueAsync("09/04/2024");
        await form.SaveAsync();

        (await user.GetProductAsync(OpenedMascara.Name)).Should().BeEquivalentTo(new { UsageStatus = usageStatus, OpenedMascara.OpenedOn });
    }

    /// <summary>The expiry date, or the end of the period after opening when that comes first.</summary>
    [Fact]
    public async Task BestUsedBy_FollowsWhatIsFilledIn()
    {
        var user = await SignInAsync();
        await user.AddAsync(OpenedMascara with { ExpiresOn = new DateOnly(2024, 12, 31) });
        var form = await OpenFormAsync(OpenedMascara.Name);
        var result = form.Root.Locator(".use-by-result");
        await Expect(result).ToContainTextAsync("Best used by 09/10/2024");
        await Expect(result).ToContainTextAsync("Past its best");

        await form.FillAsync("Period after opening (months)", "12");
        await Expect(result).ToContainTextAsync("Best used by 31/12/2024");

        await form.ClearAsync("Expires on");
        await Expect(result).ToContainTextAsync("Best used by 09/04/2025");

        await form.ClearAsync("Period after opening (months)");
        await Expect(result).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Status_ChangedToWishlist_ForgetsTheUseAndThePurchase()
    {
        var user = await SignInAsync();
        await user.AddAsync(OpenedMascara with
        {
            ExpiresOn = new DateOnly(2026, 3, 9),
            PurchaseDate = new DateOnly(2024, 3, 9),
            PurchasePrice = 39.95m,
            PurchaseOrigin = PurchaseOrigin.Secondhand
        });
        var form = await OpenFormAsync(OpenedMascara.Name);

        await form.ChooseAsync("Status", "Wishlist");
        foreach (var field in new[] { "Usage status", "Opened on", "Period after opening (months)", "Expires on", "Purchase date", "Price paid" })
            await Expect(form.Field(field)).ToBeHiddenAsync();
        await Expect(form.Option("Secondhand")).ToBeHiddenAsync();
        await form.SaveAsync();

        await Expect(App.Item(OpenedMascara.Name).WishlistBadge).ToBeVisibleAsync();
        (await user.GetProductAsync(OpenedMascara.Name)).Should().BeEquivalentTo(new
        {
            Status = CollectionStatus.Wishlist,
            UsageStatus = (UsageStatus?)null,
            OpenedOn = (DateOnly?)null,
            // The same for every one of them, so it also counts for the one that is wished for.
            PeriodAfterOpeningMonths = 6,
            ExpiresOn = (DateOnly?)null,
            PurchaseDate = (DateOnly?)null,
            PurchasePrice = (decimal?)null,
            PurchaseOrigin = (PurchaseOrigin?)null
        });
    }

    private async Task<DialogElement> OpenFormAsync(string product)
    {
        await App.OpenAsync("/products");
        return await App.OpenEditFormAsync(product);
    }
}
