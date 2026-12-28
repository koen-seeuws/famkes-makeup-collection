using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Tools;

public sealed class ToolsPageTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task Tools_WithoutAny_InviteToAddOne()
    {
        await SignInAsync();

        await App.OpenAsync("/tools");

        await Expect(App.EmptyState.Root.GetByText("No tools here yet")).ToBeVisibleAsync();
        await Expect(App.EmptyState.Root.GetByText("Brushes, sponges, a lash curler, your makeup bag: keep track of them here.")).ToBeVisibleAsync();
        await Expect(App.Button("Add tool")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Card_OfAnOwnedTool_ShowsWhatMattersMost()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Powder Brush") with
        {
            Brand = "Petalis",
            Model = "P-104",
            Colour = "Lilac",
            PurchasePrice = 45.5m,
            Notes = "The cap is missing."
        }, TestPictures.Blue);

        await App.OpenAsync("/tools");

        var card = App.Item("Powder Brush");
        await Expect(card.Subtitle).ToHaveTextAsync("Petalis · P-104 · Lilac");
        await Expect(card.Price).ToContainTextAsync("45,50");
        await Expect(card.NotesIcon).ToBeVisibleAsync();
        await Expect(card.Picture).ToBeVisibleAsync();
        await Expect(card.WishlistBadge).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Card_ShowsHowManyThereAre_WhenMoreThanOne()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Powder Puff") with { Quantity = 4 });
        await user.AddAsync(Items.Tool("Fan Brush"));

        await App.OpenAsync("/tools");

        await Expect(App.Item("Powder Puff").Quantity).ToHaveTextAsync("×4");
        await Expect(App.Item("Fan Brush").Root).ToBeVisibleAsync();
        await Expect(App.Item("Fan Brush").Quantity).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Card_ShowsWhatKindOfToolItIs()
    {
        var names = new Dictionary<ToolType, string>
        {
            [ToolType.Brush] = "Brush",
            [ToolType.SpongeOrPuff] = "Sponge or puff",
            [ToolType.LashCurler] = "Lash curler",
            [ToolType.TweezersOrScissors] = "Tweezers or scissors",
            [ToolType.Mirror] = "Mirror",
            [ToolType.Cleaner] = "Cleaner",
            [ToolType.Storage] = "Storage",
            [ToolType.Device] = "Device",
            [ToolType.Other] = "Other"
        };
        names.Keys.Should().BeEquivalentTo(Enum.GetValues<ToolType>());
        var user = await SignInAsync();
        foreach (var type in names.Keys)
            await user.AddAsync(Items.Tool($"My {type}", type));

        await App.OpenAsync("/tools");

        foreach (var (type, name) in names)
            await Expect(App.Item($"My {type}").Tags).ToHaveTextAsync([name]);
    }

    /// <summary>Only what needs attention, and only of what is owned.</summary>
    [Theory]
    [InlineData(ItemCondition.New, CollectionStatus.Owned, "Brush")]
    [InlineData(ItemCondition.Good, CollectionStatus.Owned, "Brush")]
    [InlineData(ItemCondition.Worn, CollectionStatus.Owned, "Brush", "Worn")]
    [InlineData(ItemCondition.NeedsReplacing, CollectionStatus.Owned, "Brush", "Needs replacing")]
    [InlineData(ItemCondition.NeedsReplacing, CollectionStatus.Wishlist, "Brush")]
    public async Task Card_ShowsTheCondition_WhenItIsNotGoodAnyMore(ItemCondition condition, CollectionStatus status, params string[] tags)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush") with { Condition = condition, Status = status });

        await App.OpenAsync("/tools");

        await Expect(App.Item("Fan Brush").Tags).ToHaveTextAsync(tags);
    }

    [Theory]
    // Within a type the names decide.
    [InlineData("Type", "Fan Brush", "Powder Brush", "Blending Sponge", "Lash Curler", "Makeup Bag")]
    [InlineData("Name", "Blending Sponge", "Fan Brush", "Lash Curler", "Makeup Bag", "Powder Brush")]
    // Unknown comes last.
    [InlineData("Brand", "Powder Brush", "Blending Sponge", "Lash Curler", "Fan Brush", "Makeup Bag")]
    [InlineData("Recently bought", "Makeup Bag", "Fan Brush", "Powder Brush", "Lash Curler", "Blending Sponge")]
    [InlineData("Recently added", "Powder Brush", "Fan Brush", "Makeup Bag", "Lash Curler", "Blending Sponge")]
    public async Task SortBy_OrdersTheTools(string sort, params string[] expected)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Blending Sponge", ToolType.SpongeOrPuff) with { Brand = "Petalis" });
        await user.AddAsync(Items.Tool("Lash Curler", ToolType.LashCurler) with { Brand = "Petalis", PurchaseDate = new DateOnly(2020, 6, 1) });
        await user.AddAsync(Items.Tool("Makeup Bag", ToolType.Storage) with { PurchaseDate = new DateOnly(2024, 6, 1) });
        await user.AddAsync(Items.Tool("Fan Brush") with { PurchaseDate = new DateOnly(2023, 6, 1) });
        await user.AddAsync(Items.Tool("Powder Brush") with { Brand = "Bloomly", PurchaseDate = new DateOnly(2022, 6, 1) });
        await user.SetAddedAtAsync("Blending Sponge", null);
        await user.SetAddedAtAsync("Lash Curler", null);
        await App.OpenAsync("/tools");
        await Expect(App.Toolbar.Field("Sort by")).ToHaveValueAsync("Type");

        if (sort != "Type")
            await App.SortByAsync(sort);

        await Expect(App.ItemTitles).ToHaveTextAsync(expected);
    }
}
