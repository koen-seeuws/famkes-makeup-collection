using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Tools;

public sealed class AddToolTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task AddTool_WithOnlyAName_IsABrushInGoodCondition()
    {
        var user = await SignInAsync();
        var dialog = await OpenFormAsync();

        await dialog.FillAsync("Name", "Fan Brush");
        await dialog.SaveAsync();

        await App.ExpectMessageAsync("'Fan Brush' added.");
        await Expect(App.Item("Fan Brush").Tags).ToHaveTextAsync(["Brush"]);
        await Expect(App.Item("Fan Brush").Subtitle).ToHaveCountAsync(0);
        (await user.GetToolAsync("Fan Brush")).Should().BeEquivalentTo(new { Type = ToolType.Brush, Condition = ItemCondition.Good, Quantity = 1 });
    }

    [Fact]
    public async Task AddTool_WithEverythingFilledIn_KeepsEverything()
    {
        var user = await SignInAsync();
        var dialog = await OpenFormAsync();
        var firstOfTheMonth = DateOnly.FromDateTime(DateTime.Today.AddDays(1 - DateTime.Today.Day));

        await dialog.FillAsync("Name", "Blending Sponge");
        await dialog.ChooseAsync("Type", "Sponge or puff");
        await dialog.FillAsync("Brand", "Bloomly");
        await dialog.FillAsync("Model", "Drop 2");
        await dialog.FillAsync("Colour", "Lilac");
        await dialog.FillAsync("Quantity", "3");
        await dialog.ChooseAsync("Condition", "Needs replacing");
        await dialog.PickDayAsync("Purchase date", 1);
        await dialog.FillAsync("Retail price", "25");
        await dialog.FillAsync("Price paid", "19,75");
        await dialog.Option("New").ClickAsync();
        await dialog.FillAsync("Notes", "One for each bag.");
        await dialog.SaveAsync();

        (await user.GetToolAsync("Blending Sponge")).Should().BeEquivalentTo(new
        {
            Type = ToolType.SpongeOrPuff,
            Brand = "Bloomly",
            Model = "Drop 2",
            Colour = "Lilac",
            Quantity = 3,
            Status = CollectionStatus.Owned,
            Condition = ItemCondition.NeedsReplacing,
            PurchaseDate = firstOfTheMonth,
            RetailPrice = 25m,
            PurchasePrice = 19.75m,
            PurchaseOrigin = PurchaseOrigin.New,
            Notes = "One for each bag."
        });
    }

    [Fact]
    public async Task AddTool_WithoutName_SaysWhatIsMissing()
    {
        await SignInAsync();
        var dialog = await OpenFormAsync();

        await dialog.Button("Save").ClickAsync();

        await Expect(dialog.Root.GetByText("Enter a name.")).ToBeVisibleAsync();
        await App.OpenAsync("/tools");
        await Expect(App.EmptyState.Root.GetByText("No tools here yet")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task AddTool_ForTheWishlist_ForgetsThePurchase()
    {
        var user = await SignInAsync();
        var dialog = await OpenFormAsync();

        await dialog.FillAsync("Name", "Lash Curler");
        await dialog.FillAsync("Price paid", "50");
        await dialog.ChooseAsync("Status", "Wishlist");
        await Expect(dialog.Field("Price paid")).ToBeHiddenAsync();
        await dialog.SaveAsync();

        await Expect(App.Item("Lash Curler").WishlistBadge).ToBeVisibleAsync();
        (await user.GetToolAsync("Lash Curler")).Should()
            .BeEquivalentTo(new { Status = CollectionStatus.Wishlist, PurchasePrice = (decimal?)null });
    }

    [Fact]
    public async Task AddTool_WithAWellKnownBrandInOtherSpelling_UsesTheUsualOne()
    {
        await SignInAsync();
        var dialog = await OpenFormAsync();

        await dialog.FillAsync("Name", "Slant Tweezers");
        await dialog.FillAsync("Brand", "tweezerman");
        await dialog.SaveAsync();

        await Expect(App.Item("Slant Tweezers").Subtitle).ToHaveTextAsync("Tweezerman");
    }

    [Theory]
    [InlineData("0", "1")]
    [InlineData("100", "99")]
    public async Task Quantity_OutsideTheLimits_BecomesTheNearestOneAllowed(string typed, string expected)
    {
        await SignInAsync();
        var dialog = await OpenFormAsync();

        await dialog.FillAsync("Quantity", typed);

        await Expect(dialog.Field("Quantity")).ToHaveValueAsync(expected);
    }

    [Fact]
    public async Task Quantity_OfMoreThanOne_AsksThePriceOfAllTogether()
    {
        await SignInAsync();
        var dialog = await OpenFormAsync();
        var hint = dialog.Root.GetByText("For all of them together");
        await Expect(dialog.Field("Price paid")).ToBeVisibleAsync();
        await Expect(hint).ToBeHiddenAsync();

        await dialog.FillAsync("Quantity", "2");

        await Expect(hint).ToBeVisibleAsync();
        await Expect(dialog.Root.GetByText("What they normally cost in the shop, all together")).ToBeVisibleAsync();
    }

    private Task<DialogElement> OpenFormAsync() => App.OpenAddFormAsync("/tools", "Add tool");
}
