using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;
using FamkesMakeupCollection.Tests.Playwright.Wishlist;

namespace FamkesMakeupCollection.Tests.Playwright.Navigation;

/// <summary>After an item is added or edited, the page shows it in the middle of the screen, wherever its card is.</summary>
public sealed class ShowSavedItemTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    /// <summary>"Item 01" to "Item 40": more than fit on the screen, so also the ones halfway can be in the middle of it.</summary>
    private static readonly IReadOnlyList<string> Names = Enumerable.Range(1, 40).Select(number => $"Item {number:00}").ToList();

    [Theory]
    [InlineData("/products", CollectionItemType.Product)]
    [InlineData("/tools", CollectionItemType.Tool)]
    [InlineData("/wishlist", CollectionItemType.Product)]
    [InlineData("/wishlist", CollectionItemType.Tool)]
    public async Task Edit_MovingTheItem_ShowsItInTheMiddle(string path, CollectionItemType kind)
    {
        await SignInWithItemsAsync(kind);
        await App.OpenAsync(path);

        var form = await App.OpenEditFormAsync("Item 01");
        await form.FillAsync("Name", "Item 25 bis");
        await form.SaveAsync();

        await App.Item("Item 25 bis").ExpectInTheMiddleAsync();
    }

    [Fact]
    public async Task Edit_MovingAProductToAnotherGroup_ShowsItInTheMiddle()
    {
        var user = await SignInAsync();
        foreach (var name in Names)
            await user.AddAsync(Items.Product(name, category: ProductCategory.Face));
        foreach (var name in Names)
            await user.AddAsync(Items.Product($"{name} Gloss", category: ProductCategory.Lips));
        await App.OpenAsync("/products");
        await App.GroupByCategorySwitch().ClickAsync();

        var form = await App.OpenEditFormAsync("Item 01");
        await form.ChooseAsync("Category", "Lips");
        await form.SaveAsync();

        await Expect(App.GroupTitles).ToHaveTextAsync(["Face 39", "Lips 41"]);
        await App.Item("Item 01").ExpectInTheMiddleAsync();
    }

    [Fact]
    public async Task Edit_LeavingTheItemInPlace_ShowsItInTheMiddle()
    {
        await SignInWithItemsAsync(CollectionItemType.Product);
        await App.OpenAsync("/products");

        var form = await App.OpenEditFormAsync("Item 20");
        await form.FillAsync("Shade", "04 Rosewood");
        await form.SaveAsync();

        await Expect(App.Item("Item 20").Subtitle).ToContainTextAsync("04 Rosewood");
        await App.Item("Item 20").ExpectInTheMiddleAsync();
    }

    [Fact]
    public async Task Edit_OnAPhone_ShowsTheItemInTheMiddle()
    {
        await Page.SetViewportSizeAsync(390, 844);
        await SignInWithItemsAsync(CollectionItemType.Product);
        await App.OpenAsync("/products");

        var form = await App.OpenEditFormAsync("Item 01");
        await form.FillAsync("Name", "Item 25 bis");
        await form.SaveAsync();

        await App.Item("Item 25 bis").ExpectInTheMiddleAsync();
    }

    /// <summary>The app bar covers the top of the screen, and there is no room for the whole card in the middle.</summary>
    [Fact]
    public async Task Edit_OnAPhoneThatIsTurned_ShowsTheItemRightBelowTheAppBar()
    {
        await Page.SetViewportSizeAsync(844, 340);
        await SignInWithItemsAsync(CollectionItemType.Product);
        await App.OpenAsync("/products");

        var form = await App.OpenEditFormAsync("Item 01");
        await form.FillAsync("Name", "Item 25 bis");
        await form.SaveAsync();

        await App.Item("Item 25 bis").ExpectRightBelowAsync(Page.Locator(".mud-appbar"));
    }

    [Fact]
    public async Task Edit_SoTheItemNoLongerMatchesTheSearch_DoesNotScroll()
    {
        await SignInWithItemsAsync(CollectionItemType.Product);
        await App.OpenAsync("/products");
        await App.SearchField.FillAsync("Item");

        var form = await App.OpenEditFormAsync("Item 01");
        await form.FillAsync("Name", "Velvet Lipstick");
        await form.SaveAsync();

        await App.ExpectProductsAsync([.. Names.Skip(1)]);
        (await ScrollPositionAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Edit_TakingTheItemOffTheWishlist_DoesNotScroll()
    {
        await SignInWithItemsAsync(CollectionItemType.Product);
        await App.OpenAsync("/wishlist");

        var form = await App.OpenEditFormAsync("Item 01");
        await form.ChooseAsync("Status", "Owned");
        await form.SaveAsync();

        await App.ExpectProductsAsync([.. Names.Skip(1)]);
        (await ScrollPositionAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Edit_Cancelled_DoesNotScroll()
    {
        await SignInWithItemsAsync(CollectionItemType.Product);
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Item 20");
        var before = await ScrollPositionAsync();

        await form.FillAsync("Name", "Item 01 bis");
        await form.ConfirmAsync("Cancel");

        (await ScrollPositionAsync()).Should().Be(before).And.BePositive();
    }

    [Theory]
    [InlineData("/products", "Add product", "Add product", CollectionItemType.Product)]
    [InlineData("/tools", "Add tool", "Add tool", CollectionItemType.Tool)]
    [InlineData("/wishlist", "Wish for a product", "Add product to wishlist", CollectionItemType.Product)]
    [InlineData("/wishlist", "Wish for a tool", "Add tool to wishlist", CollectionItemType.Tool)]
    public async Task Add_ShowsTheItemInTheMiddle(string path, string button, string title, CollectionItemType kind)
    {
        await SignInWithItemsAsync(kind);
        await App.OpenAsync(path);

        await App.Button(button).ClickAsync();
        await FillInAsync(App.Dialog(title), kind, "Item 25 bis");
        await App.Dialog(title).SaveAsync();

        await App.Item("Item 25 bis").ExpectInTheMiddleAsync();
    }

    [Fact]
    public async Task Add_OnAPhone_ShowsTheItemInTheMiddle()
    {
        await Page.SetViewportSizeAsync(390, 844);
        await SignInWithItemsAsync(CollectionItemType.Product);

        var form = await App.OpenAddFormAsync("/products", "Add product");
        await FillInAsync(form, CollectionItemType.Product, "Item 25 bis");
        await form.SaveAsync();

        await App.Item("Item 25 bis").ExpectInTheMiddleAsync();
    }

    [Fact]
    public async Task Duplicate_ShowsTheCopyInTheMiddle()
    {
        await SignInWithItemsAsync(CollectionItemType.Product);
        await App.OpenAsync("/products");

        var form = await App.OpenDuplicateFormAsync("Item 01", "product");
        await form.FillAsync("Name", "Item 25 bis");
        await form.SaveAsync();

        await App.Item("Item 25 bis").ExpectInTheMiddleAsync();
    }

    [Fact]
    public async Task Add_AnItemThatDoesNotMatchTheSearch_DoesNotScroll()
    {
        await SignInWithItemsAsync(CollectionItemType.Product);
        await App.OpenAsync("/products");
        await App.SearchField.FillAsync("Item");

        await App.Button("Add product").ClickAsync();
        await FillInAsync(App.Dialog("Add product"), CollectionItemType.Product, "Velvet Lipstick");
        await App.Dialog("Add product").SaveAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick' added.");
        await App.ExpectProductsAsync([.. Names]);
        (await ScrollPositionAsync()).Should().Be(0);
    }

    /// <summary>Fills in what a new item can't do without.</summary>
    private static async Task FillInAsync(DialogElement form, CollectionItemType kind, string name)
    {
        await form.FillAsync("Name", name);
        if (kind != CollectionItemType.Product)
            return;

        await form.FillAsync("Brand", "Bloomly");
        await form.ChooseAsync("Category", "Lips");
    }

    /// <summary>Signs in as somebody who wishes for all <see cref="Names"/>, so they are on the wishlist as well.</summary>
    private async Task SignInWithItemsAsync(CollectionItemType kind)
    {
        var user = await SignInAsync();
        foreach (var name in Names)
            await user.WishForAsync(kind, name);
    }

    private Task<double> ScrollPositionAsync() => Page.EvaluateAsync<double>("() => window.scrollY");
}
