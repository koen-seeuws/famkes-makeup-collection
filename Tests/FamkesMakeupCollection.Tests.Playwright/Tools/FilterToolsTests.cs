using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Tools;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Tools;

public sealed class FilterToolsTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Theory]
    [InlineData("powder")]
    [InlineData("petalis")]
    [InlineData("p 104")]
    [InlineData("lilac")]
    [InlineData("flea market")]
    public async Task Search_FindsToolsByAnyOfTheirDetails(string search)
    {
        await OpenWithAsync(
            Items.Tool("Powder Brush") with
            {
                Brand = "Petalis",
                Model = "P-104",
                Colour = "Lilac",
                Notes = "From the flea market."
            },
            Items.Tool("Lash Curler", ToolType.LashCurler) with { Brand = "Bloomly" });

        await App.SearchField.FillAsync(search);

        await Expect(App.ItemTitles).ToHaveTextAsync(["Powder Brush"]);
    }

    [Fact]
    public async Task Search_WithoutResults_SaysNothingMatches()
    {
        await OpenWithAsync(Items.Tool("Lash Curler"));

        await App.SearchField.FillAsync("Sponge");

        await Expect(App.EmptyState.Root.GetByText("No tools match your filters")).ToBeVisibleAsync();
        await Expect(App.ItemTitles).ToHaveCountAsync(0);

        await App.EmptyState.Button("Clear filters").ClickAsync();
        await Expect(App.ItemTitles).ToHaveTextAsync(["Lash Curler"]);
    }

    [Fact]
    public async Task StatusFilter_ShowsOwnedOrWantedTools()
    {
        await OpenWithAsync(
            Items.Tool("Fan Brush"),
            Items.Tool("Powder Brush") with { Status = CollectionStatus.Wishlist });

        await App.Toolbar.Option("Owned").ClickAsync();
        await Expect(App.ItemTitles).ToHaveTextAsync(["Fan Brush"]);

        await App.Toolbar.Option("Wishlist").ClickAsync();
        await Expect(App.ItemTitles).ToHaveTextAsync(["Powder Brush"]);

        await App.Toolbar.Option("All").ClickAsync();
        await Expect(App.ItemTitles).ToHaveTextAsync(["Fan Brush", "Powder Brush"]);
    }

    [Fact]
    public async Task TypeFilter_ShowsOnlyThatKind()
    {
        await OpenWithAsync(
            Items.Tool("Fan Brush"),
            Items.Tool("Blending Sponge", ToolType.SpongeOrPuff));

        await App.Toolbar.ChooseAsync("Type", "Sponge or puff");
        await Expect(App.ItemTitles).ToHaveTextAsync(["Blending Sponge"]);

        await App.Toolbar.ChooseAsync("Type", "All types");
        await Expect(App.ItemTitles).ToHaveTextAsync(["Fan Brush", "Blending Sponge"]);
    }

    [Theory]
    [InlineData("Petalis", "Fan Brush", "Blending Sponge")]
    [InlineData("Bloomly", "Powder Brush")]
    [InlineData("All brands", "Fan Brush", "Kabuki Brush", "Powder Brush", "Blending Sponge")]
    public async Task BrandFilter_ShowsOnlyWhatIsOfThatBrand(string brand, params string[] expected)
    {
        await OpenWithAsync(
            Items.Tool("Fan Brush") with { Brand = "Petalis" },
            Items.Tool("Blending Sponge", ToolType.SpongeOrPuff) with { Brand = "Petalis" },
            Items.Tool("Powder Brush") with { Brand = "Bloomly" },
            Items.Tool("Kabuki Brush"));

        await App.Toolbar.ChooseAsync("Brand", brand);

        await Expect(App.ItemTitles).ToHaveTextAsync(expected);
    }

    [Fact]
    public async Task BrandFilter_OffersTheBrandsThereAreToolsOf()
    {
        await OpenWithAsync(
            Items.Tool("Fan Brush") with { Brand = "Petalis" },
            Items.Tool("Powder Brush") with { Brand = "Bloomly" },
            Items.Tool("Lash Curler") with { Brand = "Bloomly" });

        await App.Toolbar.Field("Brand").ClickAsync();

        await Expect(App.Toolbar.ListOptions).ToHaveTextAsync(["All brands", "Bloomly", "Petalis"]);
    }

    /// <summary>Opens the page of somebody with these tools, and waits until they are all shown.</summary>
    private async Task OpenWithAsync(params AddToolRequest[] tools)
    {
        var user = await SignInAsync();
        foreach (var tool in tools)
            await user.AddAsync(tool);

        await App.OpenAsync("/tools");
        await Expect(App.ItemTitles).ToHaveCountAsync(tools.Length);
    }
}
