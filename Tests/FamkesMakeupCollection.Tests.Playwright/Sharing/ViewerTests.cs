using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Sharing;

/// <summary>What somebody sees who can only look at a collection. <see cref="EditorTests"/> checks that an editor sees the rest.</summary>
public sealed class ViewerTests(TestEnvironment environment) : SharingTest(environment)
{
    [Fact]
    public async Task Viewer_IsToldWhoseCollectionItIs()
    {
        var owner = await OpenAsViewerAsync("/products");

        await Expect(SharedCollection.Banner).ToHaveTextAsync(
            $"This is the collection of {owner.Name}. You can look, but not change anything.");
    }

    [Theory]
    [InlineData("/products", "Velvet Lipstick")]
    [InlineData("/tools", "Fan Brush")]
    public async Task Viewer_SeesNoPricesAndNotes(string path, string item)
    {
        await OpenAsViewerAsync(path);

        await Expect(App.Item(item).OpenButton).ToBeVisibleAsync();
        await Expect(App.Item(item).Price).ToHaveCountAsync(0);
        await Expect(App.Item(item).NotesIcon).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("/products", "Velvet Lipstick", "Category", "Lips")]
    [InlineData("/tools", "Fan Brush", "Condition", "Good")]
    public async Task Viewer_OpeningAnItem_SeesNoPriceAndNotesAndCanNotEditOrDelete(string path, string item, string label, string value)
    {
        await OpenAsViewerAsync(path);

        var details = await App.OpenDetailsAsync(item);

        await Expect(details.Detail(label)).ToHaveTextAsync(value);
        await Expect(details.Detail("Added on")).ToBeVisibleAsync();
        await Expect(details.Button("Close")).ToBeVisibleAsync();
        await Expect(details.Detail("Price paid")).ToHaveCountAsync(0);
        await Expect(details.Detail("Retail price")).ToHaveCountAsync(0);
        await Expect(details.Detail("Saved")).ToHaveCountAsync(0);
        await Expect(details.Root).Not.ToContainTextAsync("From the flea market.");
        await Expect(details.Button("Edit")).ToHaveCountAsync(0);
        await Expect(details.Button("Delete")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("/products", "Velvet Lipstick", "Add product")]
    [InlineData("/tools", "Fan Brush", "Add tool")]
    public async Task Viewer_CanNotAdd(string path, string item, string addButton)
    {
        await OpenAsViewerAsync(path);

        await Expect(App.Item(item).OpenButton).ToBeVisibleAsync();
        await Expect(App.Button(addButton)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Viewer_CanNotAdd_FromPinnedFiltersOnAPhone()
    {
        await Page.SetViewportSizeAsync(390, 844);
        await OpenAsViewerAsync("/products");

        await App.PinButton.ClickAsync();

        await Expect(App.Toolbar.Button("Filters")).ToBeVisibleAsync();
        await Expect(App.Button("Add product")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Viewer_OnTheWishlist_CanOnlyLook()
    {
        await OpenAsViewerAsync("/wishlist");

        await Expect(App.Item("Silk Blush").OpenButton).ToBeVisibleAsync();
        await Expect(App.Item("Silk Blush").GotItButton).ToHaveCountAsync(0);
        foreach (var button in new[] { "Wish for a product", "Wish for a tool" })
            await Expect(App.Button(button)).ToHaveCountAsync(0);

        var details = await App.OpenDetailsAsync("Silk Blush");
        await Expect(details.Button("Close")).ToBeVisibleAsync();
        await Expect(details.Button("Edit")).ToHaveCountAsync(0);
        await Expect(details.Button("Delete")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Viewer_CanNotSortByPrice()
    {
        await OpenAsViewerAsync("/products");
        await Expect(App.Item("Velvet Lipstick").Root).ToBeVisibleAsync();

        await App.Toolbar.Field("Sort by").ClickAsync();

        await Expect(App.Toolbar.ListOptions).ToHaveTextAsync(["Name", "Brand", "Recently bought", "Recently added", "Use by"]);
    }

    [Fact]
    public async Task Viewer_SeesTheDashboardWithoutTotalSpent()
    {
        await OpenAsViewerAsync("/");

        var dashboard = new DashboardPage(Page);
        await Expect(dashboard.Stat("Products").Value).ToHaveTextAsync("1");
        await Expect(dashboard.Stat("Total spent").Root).ToHaveCountAsync(0);
        await Expect(dashboard.UsageStatus.GetByText("No product has a usage status yet.")).ToBeVisibleAsync();
        await Expect(dashboard.UseSoon).Not.ToContainTextAsync("Fill in when you opened a product");
    }

    [Fact]
    public async Task Viewer_OfAnEmptyCollection_IsNotAskedToAddSomething()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Viewer);

        await OpenCollectionOfAsync(owner, "/");

        await Expect(Page.GetByText("This collection is still empty")).ToBeVisibleAsync();
        await Expect(App.Button("Add your first product")).ToHaveCountAsync(0);
    }

    /// <summary>Opens a page of a collection with something of everything.</summary>
    /// <returns>The owner of the collection.</returns>
    private async Task<TestUser> OpenAsViewerAsync(string path)
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Viewer);
        await owner.AddAsync(Items.Product("Velvet Lipstick") with { RetailPrice = 49.95m, PurchasePrice = 39.95m, Notes = "From the flea market." });
        await owner.AddAsync(Items.Product("Silk Blush") with { Status = CollectionStatus.Wishlist });
        await owner.AddAsync(Items.Tool("Fan Brush") with { PurchasePrice = 60, Notes = "From the flea market." });
        await OpenCollectionOfAsync(owner, path);
        return owner;
    }
}
